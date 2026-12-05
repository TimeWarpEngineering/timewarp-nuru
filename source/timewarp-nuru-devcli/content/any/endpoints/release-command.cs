#region Purpose
// Cuts a release from the props version: reads <Version> from
// source/Directory.Build.props, runs every release-guard (working tree,
// branch, sync with origin, tag availability, publish state, CI run
// existence), then creates the annotated tag and the GitHub Release
// (kanban task 458-006, parent 458 finding F7). Humans type the version
// exactly once — in the props bump PR; the tag is derived, never hand-typed.
#endregion
#region Design
// D1 guard order (fail-fast, precise messages — see release-guard.cs Design
// region for the rationale behind each individual verdict): props version
// readable -> gh available/authed -> tree clean -> on master -> synced with
// origin -> tag v{Version} absent local AND remote -> check-version 3-state
// (None proceed; All/Partial refuse) -> step 8, the release target: the
// newest first-parent commit (within ReleaseTargetWalkLimit of HEAD) with a
// successful CI run of workflow.yml, where every commit after it changes only
// kanban/ (kanban task 543; else the release event would fail at locate-run).
// A run counts only when it has a live Packages-* artifact (kanban task 568):
// a probe dispatch run at HEAD is printed as skipped and the walk goes on.
// The walk asks gh for runs one commit at a time and stops at the first green
// commit or the first commit outside kanban/, so a release at a green HEAD
// costs one gh call, as before. When the target is behind HEAD, <Version> is
// re-read at the target with `git show` and must match the version steps 6
// and 7 checked (ReleaseGuard.CheckTargetVersion). Step 9 (kanban task 592): the
// target's tree must carry a valid ganda-audit note under the mode the release job
// uses (ReleaseAttestationGuard); it runs in --dry-run too, before anything is tagged.
//
// D2: pure per-guard classifiers live in release-guard.cs (GuardVerdict);
// this handler owns the git/gh process orchestration and prints a short
// progress line per passed guard. workflow-command.cs's private release-gate
// helpers (CheckTagPinAsync, LocateCiRunAsync, ...) are repo-local and not
// reused directly — the small shell sequences below are re-implemented here,
// while the shared pure logic (PublishStateClassifier, CiRunPromotion,
// DevCliJsonContext) IS reused.
//
// D3: annotated local tag at the release target sha (step 8: HEAD, or the
// green commit HEAD is kanban-only commits past) -> push tag -> `gh release
// create v{X} --title v{X} --generate-notes --verify-tag [--prerelease]`
// (--prerelease iff the version has a SemVer prerelease suffix, mirroring
// NuGet — task 486). Not `--target`:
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
// D5: this closes the 458-005/458-002 untagged-double-break-glass residual
// for tooling-cut releases — the tag is created BEFORE anything is
// published, so any resume has a concrete, tag-pinned commit to match
// against (workflow-command.cs's tag-pin check). No endpoint-level test:
// every guard needs real git/gh process execution to exercise meaningfully;
// see release-guard.cs's pure matrix tests and this task's --dry-run
// verification runs instead.
//
// D6 (kanban tasks 536, 564): step 7 reads the repo's declared feeds
// (checkVersionConfig.feeds through PackageFeedsResolver, the same resolver
// check-version uses; default nuget.org) through
// NuGetVersionService.LookupAsync, so the All and Partial refusals count a
// package as published when any declared feed lists the version. A version
// on no declared feed while a declared GitHub Packages feed is unreadable
// refuses with PackageFeedLookup.FormatUnknownRefusal (feed, status, fix).
// The feed set is resolved in step 1, before any network call.
//
// D7 (kanban task 581, 500-line cap): steps 6, 7, 9 and 11 and the step 8 walk
// live in release-command.guards.cs; Handle keeps the step order and exit codes.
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

      // --- Step 1: props version -----------------------------------------
      string? repoRoot = Git.FindRoot();
      string? version = PropsVersionReader.Read(repoRoot);

      if (version is null)
      {
        Terminal.WriteErrorLine("Error: could not read <Version> from source/Directory.Build.props");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string tag = $"v{version}";

      // Feed set (kanban task 564): resolved here, before any network call, so a
      // typo in checkVersionConfig.feeds fails fast. Step 7 reads only these feeds.
      RepoConfig repoConfig = await RepoConfigService.GetConfigAsync(cancellationToken).ConfigureAwait(false);
      PackageFeedsResolution packageFeedsResolution = PackageFeedsResolver.Resolve(repoConfig.CheckVersionConfig?.Feeds);
      if (packageFeedsResolution.Error is not null)
      {
        Terminal.WriteErrorLine($"Error: {packageFeedsResolution.Error}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      // --- Step 2: gh available/authed ------------------------------------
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
        Terminal.WriteErrorLine("Error: gh CLI not found — install gh, then run 'gh auth login'.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (ghAuthCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: gh is not authenticated — run 'gh auth login'.\n{ghAuthCommandOutput.Stderr.Trim()}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine("✓ gh authenticated".Green());

      // --- Step 3: working tree clean --------------------------------------
      CommandOutput statusCommandOutput = await Shell.Builder("git")
        .WithArguments("status", "--porcelain")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      GuardVerdict treeGuardVerdict = ReleaseGuard.CheckWorkingTree(statusCommandOutput.Stdout);
      if (!treeGuardVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {treeGuardVerdict.Reason}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine("✓ working tree clean".Green());

      // --- Step 4: on master -------------------------------------------------
      CommandOutput branchCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "--abbrev-ref", "HEAD")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      string? currentBranch = branchCommandOutput.ExitCode == 0 ? branchCommandOutput.Stdout.Trim() : null;

      GuardVerdict branchGuardVerdict = ReleaseGuard.CheckBranch(currentBranch);
      if (!branchGuardVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {branchGuardVerdict.Reason}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine("✓ on master".Green());

      // --- Step 5: synced with origin/master, then headSha --------------------
      CommandOutput fetchCommandOutput = await Shell.Builder("git")
        .WithArguments("fetch", "origin", "master")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (fetchCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: git fetch origin master failed.\n{fetchCommandOutput.Stderr.Trim()}");
        Environment.ExitCode = 1;
        return Unit.Value;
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
        Terminal.WriteErrorLine($"Error: could not determine sync status with origin/master.\n{detail}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      GuardVerdict syncGuardVerdict = ReleaseGuard.CheckSync(aheadCount, behindCount);
      if (!syncGuardVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {syncGuardVerdict.Reason}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine("✓ in sync with origin/master".Green());

      CommandOutput headShaCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "HEAD")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (headShaCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: could not resolve HEAD commit.\n{headShaCommandOutput.Stderr.Trim()}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string headSha = headShaCommandOutput.Stdout.Trim();

      // --- Step 6: tag v{Version} absent local AND remote --------------------
      if (!await CheckTagAvailableAsync(tag, cancellationToken).ConfigureAwait(false))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      // --- Step 7: check-version 3-state gate ---------------------------------
      if (!await CheckNotYetPublishedAsync(repoConfig, repoRoot, version, packageFeedsResolution, cancellationToken).ConfigureAwait(false))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      // --- Step 8: release target — newest green commit, kanban-only after it --
      ReleaseTargetVerdict? releaseTargetVerdict = await LocateReleaseTargetAsync(headSha, cancellationToken).ConfigureAwait(false);
      if (releaseTargetVerdict is null)
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (!releaseTargetVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {releaseTargetVerdict.Reason}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string targetSha = releaseTargetVerdict.TargetSha!;

      if (releaseTargetVerdict.SkippedCommitCount == 0)
      {
        Terminal.WriteLine($"✓ successful CI run found ({releaseTargetVerdict.RunId})".Green());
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
          Terminal.WriteErrorLine($"Error: git show {ShortSha(targetSha)}:source/Directory.Build.props failed.\n{targetPropsCommandOutput.Stderr.Trim()}");
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        string? targetVersion = null;
        try
        {
          targetVersion = PropsVersionReader.Parse(targetPropsCommandOutput.Stdout);
        }
        catch (System.Xml.XmlException)
        {
          // Unparseable props at the target: CheckTargetVersion refuses it as unreadable.
        }

        GuardVerdict targetVersionGuardVerdict = ReleaseGuard.CheckTargetVersion(version, targetVersion, targetSha);
        if (!targetVersionGuardVerdict.Ok)
        {
          Terminal.WriteErrorLine($"Error: {targetVersionGuardVerdict.Reason}");
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        Terminal.WriteLine($"✓ HEAD is {releaseTargetVerdict.SkippedCommitCount} kanban-only commit(s) past {ShortSha(targetSha)} (CI run {releaseTargetVerdict.RunId})".Green());
      }

      // --- Step 9: release target tree attested --------------------------------
      if (!await CheckTargetAttestedAsync(repoConfig, repoRoot, targetSha, headSha, cancellationToken).ConfigureAwait(false))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      // --- Step 10: --dry-run stops here --------------------------------------
      string tagCommand = $"git tag -a {tag} -m \"Release {tag}\" {targetSha}";
      string pushCommand = $"git push origin {tag}";
      GhReleaseCreateBuilder ghReleaseCreateBuilder = ReleaseGuard.BuildReleaseCreate(tag, version);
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

      // --- Step 11: execute — tag, push, gh release create --------------------
      await ExecuteReleaseAsync(tag, targetSha, ghReleaseCreateBuilder, releaseCommand, cancellationToken).ConfigureAwait(false);
      return Unit.Value;
    }
  }
}
