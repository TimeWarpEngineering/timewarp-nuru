#region Purpose
// ReleaseCommand.Handler steps split out of Handle: the tag-availability guard, the
// check-version publish-state gate, the release-target walk, the release-target attestation
// guard and the tag/push/gh release create execution. Guard helpers print their own refusal and return false;
// Handle sets the exit code.
#endregion
#region Design
// CheckTagAvailableAsync: the tag must be absent locally and on origin. A non-zero local
// rev-parse with empty stderr means the tag is absent; any stderr text or a failing ls-remote is an
// error, not "available", so an unreachable origin never reads as a free tag.
//
// CheckNotYetPublishedAsync: package ids come from checkVersionConfig.packages, else the derived
// packable projects. Ids are validated against the NuGet id grammar before any HTTP call. The
// lookup fails closed: an unreachable or erroring feed is refused, never read as "not yet
// published". A version on no declared feed while a declared GitHub Packages feed was unreadable
// is refused with that feed's own message, not the already-released one. Then the 3-state publish
// classification (None proceeds; Partial and All refuse) decides.
//
// CheckTargetAttestedAsync: the mode comes from the repo's attestation config as the release job
// resolves it; mode Off skips verification. A warn verdict prints and passes, a refusal returns
// false. Verification errors print and refuse.
//
// ExecuteReleaseAsync: tag locally, push, then gh release create. A push failure deletes the
// local tag (nothing is public yet). A release-create failure after the push keeps the tag, since
// it is public, prints the exact command to retry by hand, and re-running dev release refuses at
// the tag-availability guard by design.
//
// LocateReleaseTargetAsync: walks first-parent history from HEAD, at most the walk limit. A run
// counts only when the release event could promote it, meaning a live Packages-* artifact; a
// probe dispatch run is printed as skipped and the commit is walked like one with no run. Changed
// paths are listed with --no-renames so a move from source/ into kanban/ still shows the source/
// path, whatever diff.renames is set to. The walk stops at the first releasable commit or the
// first commit touching a path outside kanban/. Returns null after printing the error when git or
// gh fails.
#endregion

namespace DevCli;

internal sealed partial class ReleaseCommand
{
  internal sealed partial class Handler
  {
    private async Task<bool> CheckTagAvailableAsync(string tag, CancellationToken cancellationToken)
    {
      CommandOutput localTagCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "-q", "--verify", $"refs/tags/{tag}")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      bool existsLocally;
      if (localTagCommandOutput.ExitCode == 0)
      {
        existsLocally = true;
      }
      else if (string.IsNullOrWhiteSpace(localTagCommandOutput.Stderr))
      {
        existsLocally = false;
      }
      else
      {
        Terminal.WriteErrorLine($"Error: could not check for local tag {tag}.\n{localTagCommandOutput.Stderr.Trim()}");
        return false;
      }

      CommandOutput remoteTagCommandOutput = await Shell.Builder("git")
        .WithArguments("ls-remote", "--tags", "origin", $"refs/tags/{tag}")
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (remoteTagCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: could not check for remote tag {tag}.\n{remoteTagCommandOutput.Stderr.Trim()}");
        return false;
      }

      bool existsOnRemote = !string.IsNullOrWhiteSpace(remoteTagCommandOutput.Stdout);

      GuardVerdict tagGuardVerdict = ReleaseGuard.CheckTagAvailability(tag, existsLocally, existsOnRemote);
      if (!tagGuardVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {tagGuardVerdict.Reason}");
        return false;
      }

      Terminal.WriteLine($"✓ tag {tag} available".Green());
      return true;
    }

    private async Task<bool> CheckNotYetPublishedAsync
    (
      RepoConfig repoConfig,
      string? repoRoot,
      string version,
      PackageFeedsResolution packageFeedsResolution,
      CancellationToken cancellationToken
    )
    {
      string? packageInput = repoConfig.CheckVersionConfig?.Packages;
      IReadOnlyList<string> packages;

      if (packageInput is not null)
      {
        packages = PublishStateClassifier.ParsePackageList(packageInput);
      }
      else if (repoRoot is not null)
      {
        IReadOnlyList<PackableProject> packableProjects = await PackableProjectService
          .GetPackableProjectsAsync(repoRoot, cancellationToken)
          .ConfigureAwait(false);

        packages = [.. packableProjects.Select(packableProject => packableProject.PackageId)];
      }
      else
      {
        packages = [];
      }

      if (packages.Count == 0)
      {
        Terminal.WriteErrorLine("Error: no packable projects found under source/ and no packages configured. Use checkVersionConfig.packages in dev.jsonc.");
        return false;
      }

      List<string> invalidPackages = [.. packages.Where(p => !NuGetVersionService.IsValidPackageId(p))];
      if (invalidPackages.Count > 0)
      {
        Terminal.WriteErrorLine($"Error: invalid NuGet package id(s): {string.Join(", ", invalidPackages)}");
        return false;
      }

      List<string> alreadyPublished = [];
      foreach (string pkg in packages)
      {
        PackageFeedLookup packageFeedLookup;
        try
        {
          packageFeedLookup = await NuGetVersionService
            .LookupAsync(pkg, packageFeedsResolution.ResolvedPackageFeeds, cancellationToken)
            .ConfigureAwait(false);
        }
        catch (HttpRequestException httpRequestException)
        {
          Terminal.WriteErrorLine($"Error: NuGet lookup for '{pkg}' failed: {httpRequestException.Message}");
          Terminal.WriteErrorLine("  Cannot determine whether this version is already published; refusing to release. Retry when NuGet is reachable.");
          return false;
        }

        PackagePublishVerdict packagePublishVerdict = packageFeedLookup.Check(version);

        if (packagePublishVerdict == PackagePublishVerdict.Unknown)
        {
          foreach (string line in packageFeedLookup.FormatUnknownRefusal(version))
          {
            Terminal.WriteErrorLine(line);
          }

          return false;
        }

        if (packagePublishVerdict == PackagePublishVerdict.Published)
        {
          alreadyPublished.Add(pkg);
        }
      }

      PublishState publishState = PublishStateClassifier.Classify(packages.Count, alreadyPublished.Count);

      GuardVerdict publishGuardVerdict = ReleaseGuard.CheckPublishState(publishState, version);
      if (!publishGuardVerdict.Ok)
      {
        Terminal.WriteErrorLine($"Error: {publishGuardVerdict.Reason}");
        return false;
      }

      Terminal.WriteLine($"✓ version {version} not yet published".Green());
      return true;
    }

    private async Task<bool> CheckTargetAttestedAsync
    (
      RepoConfig repoConfig,
      string? repoRoot,
      string targetSha,
      string headSha,
      CancellationToken cancellationToken
    )
    {
      (AttestationMode attestationMode, string? modeWarning) = ReleaseAttestationGuard.ResolveReleaseMode(repoConfig.AttestationConfig?.Mode);
      if (modeWarning is not null)
      {
        Terminal.WriteLine(modeWarning.Yellow());
      }

      AttestationVerifyOutcome? attestationVerifyOutcome = null;
      if (attestationMode != AttestationMode.Off)
      {
        try
        {
          attestationVerifyOutcome = await AttestationVerifyRunner
            .VerifyAsync(repoRoot ?? Environment.CurrentDirectory, targetSha, keyOverride: null, cancellationToken)
            .ConfigureAwait(false);
        }
        catch (InvalidOperationException invalidOperationException)
        {
          Terminal.WriteErrorLine($"Error: {invalidOperationException.Message}");
          return false;
        }
      }

      ReleaseAttestationGuardVerdict releaseAttestationGuardVerdict = ReleaseAttestationGuard.Check(attestationMode, targetSha, headSha, attestationVerifyOutcome);

      switch (releaseAttestationGuardVerdict.ReleaseAttestationGuardKind)
      {
        case ReleaseAttestationGuardKind.Pass:
          Terminal.WriteLine(releaseAttestationGuardVerdict.Lines[0].Green());
          return true;

        case ReleaseAttestationGuardKind.Skipped:
          Terminal.WriteLine(releaseAttestationGuardVerdict.Lines[0]);
          return true;

        case ReleaseAttestationGuardKind.Warn:
          foreach (string line in releaseAttestationGuardVerdict.Lines)
          {
            Terminal.WriteLine(line.Yellow());
          }

          return true;

        default:
          Terminal.WriteErrorLine($"Error: {releaseAttestationGuardVerdict.Lines[0]}");
          foreach (string line in releaseAttestationGuardVerdict.Lines.Skip(1))
          {
            Terminal.WriteErrorLine(line);
          }

          return false;
      }
    }

    private async Task ExecuteReleaseAsync
    (
      string tag,
      string targetSha,
      GhReleaseCreateBuilder ghReleaseCreateBuilder,
      string releaseCommand,
      CancellationToken cancellationToken
    )
    {
      CommandOutput tagCreateCommandOutput = await Shell.Builder("git")
        .WithArguments("tag", "-a", tag, "-m", $"Release {tag}", targetSha)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (tagCreateCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: failed to create tag {tag}.\n{tagCreateCommandOutput.Stderr.Trim()}");
        Environment.ExitCode = 1;
        return;
      }

      Terminal.WriteLine($"Created tag {tag} at {ShortSha(targetSha)}.");

      CommandOutput pushCommandOutput = await Shell.Builder("git")
        .WithArguments("push", "origin", tag)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (pushCommandOutput.ExitCode != 0)
      {
        CommandOutput deleteCommandOutput = await Shell.Builder("git")
          .WithArguments("tag", "-d", tag)
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        string cleanupNote = deleteCommandOutput.ExitCode == 0
          ? "local tag deleted."
          : $"WARNING: could not delete local tag {tag} — remove it manually with 'git tag -d {tag}' before retrying. ({deleteCommandOutput.Stderr.Trim()})";

        Terminal.WriteErrorLine($"Error: failed to push tag {tag} to origin — {cleanupNote}\n{pushCommandOutput.Stderr.Trim()}");
        Environment.ExitCode = 1;
        return;
      }

      Terminal.WriteLine($"Pushed tag {tag} to origin.");

      CommandOutput releaseCreateCommandOutput = await ghReleaseCreateBuilder
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (releaseCreateCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: failed to create GitHub Release for {tag}.\n{releaseCreateCommandOutput.Stderr.Trim()}");
        Terminal.WriteErrorLine($"Recover with: {releaseCommand}");
        Terminal.WriteErrorLine("Re-running 'dev release' will refuse at the tag-availability guard by design — the tag now exists.");
        Environment.ExitCode = 1;
        return;
      }

      Terminal.WriteLine(releaseCreateCommandOutput.Stdout.Trim());
      Terminal.WriteLine($"✓ Released {tag}".Green());
    }

    private async Task<ReleaseTargetVerdict?> LocateReleaseTargetAsync(string headSha, CancellationToken cancellationToken)
    {
      CommandOutput revListCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-list", "--first-parent", $"--max-count={ReleaseGuard.ReleaseTargetWalkLimit}", headSha)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (revListCommandOutput.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"Error: git rev-list failed.\n{revListCommandOutput.Stderr.Trim()}");
        return null;
      }

      string[] shas = revListCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
      List<ReleaseTargetCommit> commits = [];

      foreach (string sha in shas)
      {
        CommandOutput runListCommandOutput = await Gh.Run().List()
          .WithWorkflow("workflow.yml")
          .WithCommit(sha)
          .WithStatus("success")
          .WithJson("databaseId", "event", "headSha", "createdAt")
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        if (runListCommandOutput.ExitCode != 0)
        {
          Terminal.WriteErrorLine($"Error: gh run list failed.\n{runListCommandOutput.Stderr.Trim()}");
          return null;
        }

        List<CiRunSummary>? runs = System.Text.Json.JsonSerializer.Deserialize(runListCommandOutput.Stdout, DevCliJsonContext.Default.ListCiRunSummary);
        IReadOnlyList<CiRunSummary> candidateRuns = CiRunPromotion.OrderCandidateRuns(runs ?? [], sha);

        long? releasableRunId = null;
        foreach (CiRunSummary ciRunSummary in candidateRuns)
        {
          CommandOutput artifactsCommandOutput = await Gh.Api($"repos/{{owner}}/{{repo}}/actions/runs/{ciRunSummary.DatabaseId}/artifacts")
            .WithNoValidation()
            .CaptureAsync(cancellationToken)
            .ConfigureAwait(false);

          if (artifactsCommandOutput.ExitCode != 0)
          {
            Terminal.WriteErrorLine($"Error: could not list the artifacts of CI run {ciRunSummary.DatabaseId}.\n{artifactsCommandOutput.Stderr.Trim()}");
            return null;
          }

          RunArtifactListResponse? runArtifactListResponse = System.Text.Json.JsonSerializer.Deserialize(artifactsCommandOutput.Stdout, DevCliJsonContext.Default.RunArtifactListResponse);
          string? skipLine = CiRunPromotion.DescribeUnreleasableRun(ciRunSummary, runArtifactListResponse?.Artifacts ?? []);

          if (skipLine is null)
          {
            releasableRunId = ciRunSummary.DatabaseId;
            break;
          }

          Terminal.WriteLine($"  {skipLine} at {ShortSha(sha)}".Yellow());
        }

        if (releasableRunId is not null)
        {
          commits.Add(new ReleaseTargetCommit(sha, [], releasableRunId));
          break;
        }

        CommandOutput diffCommandOutput = await Shell.Builder("git")
          .WithArguments("diff", "--name-only", "--no-renames", $"{sha}^1", sha)
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);

        if (diffCommandOutput.ExitCode != 0)
        {
          Terminal.WriteErrorLine($"Error: could not list the paths changed by {sha}.\n{diffCommandOutput.Stderr.Trim()}");
          return null;
        }

        string[] changedPaths = diffCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        commits.Add(new ReleaseTargetCommit(sha, changedPaths, null));

        if (ReleaseGuard.FindShippingPath(changedPaths) is not null)
        {
          break;
        }
      }

      return ReleaseGuard.SelectReleaseTarget(headSha, commits);
    }

    private static string ShortSha(string sha) => sha.Length > 7 ? sha[..7] : sha;
  }
}
