#region Purpose
// Cuts a release from the props version: reads <Version> from
// source/Directory.Build.props, runs every release-guard (working tree,
// branch, sync with origin, tag availability, publish state, CI run
// existence), then creates the annotated tag and the GitHub Release
// Humans type the version
// exactly once — in the props bump PR; the tag is derived, never hand-typed.
#endregion
#region Design
// D1 guard order (fail-fast, precise messages — see release-guard.cs Design
// region for the rationale behind each individual verdict): props version
// readable -> gh available/authed -> tree clean -> on master -> synced with
// origin -> tag v{Version} absent local AND remote -> check-version
// (only a new version proceeds) -> step 8, the release target: the
// newest first-parent commit (within ReleaseTargetWalkLimit of HEAD) with a
// successful CI run of workflow.yml, where every commit after it changes only
// kanban/ (else the release event would fail at locate-run).
// A run counts only when it has a live Packages-* artifact:
// a probe dispatch run at HEAD is printed as skipped and the walk goes on.
// The walk asks gh for runs one commit at a time and stops at the first green
// commit or the first commit outside kanban/, so a release at a green HEAD
// costs one gh call, as before. When the target is behind HEAD, <Version> is
// re-read at the target with `git show` and must match the version steps 6
// and 7 checked (ReleaseGuard.CheckTargetVersion). Step 9: the
// target's tree must carry a valid ganda-audit note under the mode the release job
// uses (ReleaseAttestationGuard); it runs in --dry-run too, before anything is tagged.
//
// D2: pure per-guard classifiers live in release-guard.cs (GuardVerdict);
// this handler owns the git/gh process orchestration and prints a short
// progress line per passed guard. CiRunLookup shares the typed workflow run
// lookup and candidate ordering with the CI job that promotes the packages.
//
// D3: annotated local tag at the release target sha (step 8: HEAD, or the
// green commit HEAD is kanban-only commits past) -> push tag -> `gh release
// create v{X} --title v{X} --generate-notes --verify-tag [--prerelease]`
// (--prerelease iff the version has a SemVer prerelease suffix, mirroring
// NuGet). Not `--target`:
// gh-created tags are lightweight and branch targets resolve server-side
// (a race against anything landing on master between guard-check and
// release-create) — pinning to the verified, already-pushed tag avoids both.
// A push failure deletes the local tag and refuses (nothing was made public
// yet, so it is safe to unwind). A release-create failure AFTER the tag was
// pushed does NOT unwind the tag — the tag is now public and re-running
// `dev release` would only refuse at the tag-availability guard, which is by
// design (the tag is the source of truth for "this version has moved past
// the two-independent-human-acts stage"); the operator instead gets the
// exact `gh release create` command to retry by hand.
//
// D4: --dry-run runs every guard (all read-only — `git fetch origin master`
// and step 9's fetch of refs/notes/ganda-audit only read remote state into
// local refs) and then
// prints the version/tag/target-sha/guard checklist/exact commands instead
// of executing them. No notes-related options: --generate-notes is the
// house convention, not a per-run choice.
//
// D5: this closes the untagged double break-glass residual
// for tooling-cut releases: the tag is created BEFORE anything is
// published, so any resume has a concrete, tag-pinned commit to match
// against (ReleasePipeline's tag-pin check). No endpoint-level test:
// every guard needs real git/gh process execution to exercise meaningfully;
// see release-guard.cs's pure matrix tests and this task's --dry-run
// verification runs instead.
//
// D6: step 7 reads the repo's declared feeds
// (checkVersionConfig.feeds through PackageFeedsResolver, the same resolver
// check-version uses; default nuget.org) through
// NuGetVersionService.LookupAsync, so the All and Partial refusals count a
// package as published when any declared feed lists the version. A version
// on no declared feed while a declared GitHub Packages feed is unreadable
// refuses with PackageFeedLookup.FormatUnknownRefusal (feed, status, fix).
// The feed set is resolved in step 1, before any network call.
//
// D7: because of the 500-line file cap, steps 6, 7, 9 and 11 and the step 8 walk
// live in release-command.guards.cs; Handle keeps the step order and exit codes.
//
// The feed set is resolved in step 1, so a typo in checkVersionConfig.feeds fails before any network
// call. When the props at a kanban-only-ahead target are unparseable, CheckTargetVersion refuses
// them as unreadable.
#endregion

namespace DevCli;

[NuruRoute("release", Description = "Cut a release: tag + GitHub Release from source/Directory.Build.props")]
internal sealed partial class ReleaseCommand : ICommand<Unit>
{
  [Option("dry-run", Description = "Run every guard and print what would be created, without creating anything")]
  public bool DryRun { get; set; }

  internal sealed partial class Handler : IRequestHandler<ReleaseCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;

    public Handler
    (
      ITerminal terminal,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService
    )
    {
      Terminal = terminal;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(ReleaseCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      string? repoRoot = Git.FindRoot();
      string? version = PropsVersionReader.Read(repoRoot);

      RepoConfig repoConfig = await RepoConfigService.GetConfigAsync(cancellationToken).ConfigureAwait(false);
      PackageFeedsResolution packageFeedsResolution = PackageFeedsResolver.Resolve(repoConfig.CheckVersionConfig?.Feeds);
      string tag = $"v{version}";
      string headSha = "";
      string targetSha = "";
      List<string> notes = [];

      Func<Task<GuardVerdict>>[] guards =
      [
        CheckInputsAsync,
        CheckAuthenticationAsync,
        CheckTreeAsync,
        CheckBranchAsync,
        CheckSyncAsync,
        ResolveHeadAsync,
        () => CheckTagAvailableAsync(tag, cancellationToken),
        () => CheckNotYetPublishedAsync(repoConfig, repoRoot, version!, packageFeedsResolution, cancellationToken),
        CheckTargetAsync,
        () => CheckTargetAttestedAsync(repoConfig, repoRoot, targetSha, headSha, notes, cancellationToken)
      ];

      foreach (Func<Task<GuardVerdict>> guard in guards)
      {
        GuardVerdict guardVerdict = await guard().ConfigureAwait(false);
        foreach (string note in notes)
        {
          Terminal.WriteLine(note);
        }

        notes.Clear();
        if (!guardVerdict.Ok)
        {
          Terminal.WriteErrorLine(guardVerdict.Reason?.StartsWith("Error:", StringComparison.Ordinal) == true
            ? guardVerdict.Reason : $"Error: {guardVerdict.Reason}");
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        if (guardVerdict.Reason is not null)
        {
          Terminal.WriteLine(guardVerdict.Reason);
        }
      }

      string tagCommand = $"git tag -a {tag} -m \"Release {tag}\" {targetSha}";
      string pushCommand = $"git push origin {tag}";
      GhReleaseCreateBuilder ghReleaseCreateBuilder = ReleaseGuard.BuildReleaseCreate(tag, version!);
      string releaseCommand = ReleaseGuard.FormatReleaseCreateCommand(ghReleaseCreateBuilder.ToArguments());

      if (command.DryRun)
      {
        Terminal.WriteLine("");
        Terminal.WriteLine("Dry run — no changes made.".Cyan());
        Terminal.WriteLine($"Version: {version}");
        Terminal.WriteLine($"Tag: {tag}");
        Terminal.WriteLine($"Target commit: {ShortSha(targetSha)} ({targetSha})");
        Terminal.WriteLine("All guards passed.");
        Terminal.WriteLine("Would run:");
        Terminal.WriteLine($"  {tagCommand}");
        Terminal.WriteLine($"  {pushCommand}");
        Terminal.WriteLine($"  {releaseCommand}");
        return Unit.Value;
      }

      await ExecuteReleaseAsync(tag, targetSha, ghReleaseCreateBuilder, releaseCommand, cancellationToken).ConfigureAwait(false);
      return Unit.Value;

      Task<GuardVerdict> CheckInputsAsync()
      {
        string? error = version is null ? "could not read <Version> from source/Directory.Build.props" : packageFeedsResolution.Error;
        return Task.FromResult(error is null ? GuardVerdict.Pass() : GuardVerdict.Fail(error));
      }

      async Task<GuardVerdict> CheckAuthenticationAsync()
      {
        CommandOutput ghAuthCommandOutput;
        try
        {
          ghAuthCommandOutput = await Gh.Auth().Status()
            .WithNoValidation()
            .CaptureAsync(cancellationToken)
            .ConfigureAwait(false);
        }
        catch (System.ComponentModel.Win32Exception)
        {
          return GuardVerdict.Fail("gh CLI not found — install gh, then run 'gh auth login'.");
        }

        if (ghAuthCommandOutput.ExitCode != 0)
        {
          return GuardVerdict.Fail($"gh is not authenticated — run 'gh auth login'.\n{ghAuthCommandOutput.Stderr.Trim()}");
        }

        return new(true, "✓ gh authenticated".Green());
      }

      async Task<GuardVerdict> CheckTreeAsync()
      {
        CommandOutput statusCommandOutput = await Shell.Builder("git")
          .WithArguments("status", "--porcelain")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        GuardVerdict treeGuardVerdict = ReleaseGuard.CheckWorkingTree(statusCommandOutput.ExitCode, statusCommandOutput.Stdout);
        if (!treeGuardVerdict.Ok)
        {
          return treeGuardVerdict;
        }

        return new(true, "✓ working tree clean".Green());
      }

      async Task<GuardVerdict> CheckBranchAsync()
      {
        CommandOutput branchCommandOutput = await Shell.Builder("git")
          .WithArguments("rev-parse", "--abbrev-ref", "HEAD")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        string? currentBranch = branchCommandOutput.ExitCode == 0 ? branchCommandOutput.Stdout.Trim() : null;

        GuardVerdict branchGuardVerdict = ReleaseGuard.CheckBranch(currentBranch);
        if (!branchGuardVerdict.Ok)
        {
          return branchGuardVerdict;
        }

        return new(true, "✓ on master".Green());
      }

      async Task<GuardVerdict> CheckSyncAsync()
      {
        CommandOutput fetchCommandOutput = await Shell.Builder("git")
          .WithArguments("fetch", "origin", "master")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        if (fetchCommandOutput.ExitCode != 0)
        {
          return GuardVerdict.Fail($"git fetch origin master failed.\n{fetchCommandOutput.Stderr.Trim()}");
        }

        CommandOutput aheadCommandOutput = await Shell.Builder("git")
          .WithArguments("rev-list", "--count", "origin/master..HEAD")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        CommandOutput behindCommandOutput = await Shell.Builder("git")
          .WithArguments("rev-list", "--count", "HEAD..origin/master")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        if (aheadCommandOutput.ExitCode != 0 || behindCommandOutput.ExitCode != 0 ||
            !int.TryParse(aheadCommandOutput.Stdout.Trim(), out int aheadCount) ||
            !int.TryParse(behindCommandOutput.Stdout.Trim(), out int behindCount))
        {
          string detail = aheadCommandOutput.ExitCode != 0 ? aheadCommandOutput.Stderr.Trim() : behindCommandOutput.Stderr.Trim();
          return GuardVerdict.Fail($"could not determine sync status with origin/master.\n{detail}");
        }

        GuardVerdict syncGuardVerdict = ReleaseGuard.CheckSync(aheadCount, behindCount);
        if (!syncGuardVerdict.Ok)
        {
          return syncGuardVerdict;
        }

        return new(true, "✓ in sync with origin/master".Green());
      }

      async Task<GuardVerdict> ResolveHeadAsync()
      {
        CommandOutput headShaCommandOutput = await Shell.Builder("git")
          .WithArguments("rev-parse", "HEAD")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        if (headShaCommandOutput.ExitCode != 0)
        {
          return GuardVerdict.Fail($"could not resolve HEAD commit.\n{headShaCommandOutput.Stderr.Trim()}");
        }

        headSha = headShaCommandOutput.Stdout.Trim();
        return GuardVerdict.Pass();
      }

      async Task<GuardVerdict> CheckTargetAsync()
      {
        ReleaseTargetVerdict releaseTargetVerdict = await LocateReleaseTargetAsync(headSha, notes, cancellationToken).ConfigureAwait(false);

        if (!releaseTargetVerdict.Ok)
        {
          return GuardVerdict.Fail(releaseTargetVerdict.Reason!);
        }

        targetSha = releaseTargetVerdict.TargetSha!;

        if (releaseTargetVerdict.SkippedCommitCount == 0)
        {
          return new(true, $"✓ successful CI run found ({releaseTargetVerdict.RunId})".Green());
        }
        else
        {
          CommandOutput targetPropsCommandOutput = await Shell.Builder("git")
            .WithArguments("show", $"{targetSha}:source/Directory.Build.props")
            .WithNoValidation()
            .CaptureAsync(cancellationToken)
            .ConfigureAwait(false);

          if (targetPropsCommandOutput.ExitCode != 0)
          {
            return GuardVerdict.Fail($"git show {ShortSha(targetSha)}:source/Directory.Build.props failed.\n{targetPropsCommandOutput.Stderr.Trim()}");
          }

          string? targetVersion = null;
          try
          {
            targetVersion = PropsVersionReader.Parse(targetPropsCommandOutput.Stdout);
          }
          catch (System.Xml.XmlException)
          {
          }

          GuardVerdict targetVersionGuardVerdict = ReleaseGuard.CheckTargetVersion(version!, targetVersion, targetSha);
          if (!targetVersionGuardVerdict.Ok)
          {
            return targetVersionGuardVerdict;
          }

          return new(true, $"✓ HEAD is {releaseTargetVerdict.SkippedCommitCount} kanban-only commit(s) past {ShortSha(targetSha)} (CI run {releaseTargetVerdict.RunId})".Green());
        }
      }
    }
  }
}
