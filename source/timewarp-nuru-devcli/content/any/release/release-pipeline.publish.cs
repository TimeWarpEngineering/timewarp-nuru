#region Purpose
// Push the verified project set to the configured feed and support partial-publish retries.
#endregion

#region Design
// Push order is cosmetic: NuGet does not validate inter-package dependencies at push time. The
// projects list is the derived packable set (IPackableProjectService), sorted by PackageId.
// Cross-check before push: no *.{version}.nupkg file in the artifacts directory may fall outside
// the derived packable set. This is stronger than a glob-only push and catches a stray or leftover
// package from a renamed or removed project. The API key, when provided, comes from OIDC Trusted
// Publishing.
// Outcome types below carry distinct verdicts that must not be collapsed into one message.
// AncestorCheckOutcome: a git-error verdict must never be coerced into not an ancestor.
// TagPinOutcome: Mismatch and GitError are distinct. Locate-run outcome: GhUnavailable (gh could
// not be launched), GhFailed (gh ran but exited nonzero, Detail carries its stderr) and
// NoMatchingRun (gh succeeded, nothing matched this commit) need different operator remediation.
// The artifact-walk outcome has an expired-run record so the exhausted abort message can name a
// run for gh run rerun guidance. The attestation policy step outcome says whether the pipeline
// must abort (mode require with a non-Valid result) and, in warn mode with a non-Valid result, the
// advisory line PR/merge repeats before the SUCCEEDED banner. Release mode ignores RepeatAdvisory
// because its gate is early and one print is enough.
// NuGet skips implicit symbol upload when the package already exists (HTTP 409).
// The feed defaults to NuGet.org. Notify once after all pushes succeed. A callback exception
// fails this stage. Retrying uses --skip-duplicate for packages already on the feed.
#endregion

namespace DevCli;

internal sealed partial class ReleasePipeline
{
  internal async Task PushAndNotifyAsync(string repoRoot, IReadOnlyList<PackableProject> projects, string version, string? apiKey)
  {
    string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");

    HashSet<string> expectedNupkgFileNames = [.. projects.Select(eachPackableProject => $"{eachPackableProject.PackageId}.{version}.nupkg")];

    string[] actualNupkgFiles = Directory.Exists(artifactsDir)
      ? Directory.GetFiles(artifactsDir, $"*.{version}.nupkg")
      : [];

    List<string> unexpectedNupkgFileNames = [];
    foreach (string filePath in actualNupkgFiles)
    {
      string fileName = Path.GetFileName(filePath);
      if (!expectedNupkgFileNames.Contains(fileName))
      {
        unexpectedNupkgFileNames.Add(fileName);
      }
    }

    if (unexpectedNupkgFileNames.Count > 0)
    {
      throw new InvalidOperationException($"Unexpected package(s) in {artifactsDir} not in the derived packable set: {string.Join(", ", unexpectedNupkgFileNames)}");
    }

    foreach (PackableProject packableProject in projects)
    {
      string nupkgPath = Path.Combine(artifactsDir, $"{packableProject.PackageId}.{version}.nupkg");

      if (!File.Exists(nupkgPath))
      {
        throw new FileNotFoundException($"Package not found: {nupkgPath}");
      }

      await PushAsync(nupkgPath, symbols: false).ConfigureAwait(false);
      string symbolPath = Path.ChangeExtension(nupkgPath, ".snupkg");
      if (File.Exists(symbolPath))
      {
        await PushAsync(symbolPath, symbols: true).ConfigureAwait(false);
      }
    }

    terminal.WriteLine("\nAll packages pushed successfully!");
    if (notifyAsync is not null)
    {
      await notifyAsync(projects, version).ConfigureAwait(false);
    }

    async Task PushAsync(string path, bool symbols)
    {
      terminal.WriteLine($"Pushing {Path.GetFileName(path)}...");

      DotNetNuGetPushBuilder dotNetNuGetPushBuilder = DotNet.NuGet()
        .WithWorkingDirectory(repoRoot)
        .Push(path)
        .WithSource(feed)
        .WithSkipDuplicate();

      if (!symbols)
      {
        dotNetNuGetPushBuilder = dotNetNuGetPushBuilder.WithNoSymbols();
      }

      if (!string.IsNullOrEmpty(apiKey))
      {
        dotNetNuGetPushBuilder = dotNetNuGetPushBuilder.WithApiKey(apiKey);
      }

      int exitCode = await dotNetNuGetPushBuilder.RunAsync();

      if (exitCode != 0)
      {
        throw new InvalidOperationException($"Failed to push {Path.GetFileName(path)}!");
      }
    }
  }

  private enum AncestorCheckStatus
  {
    Ancestor,
    NotAncestor,
    MasterUnresolvable,
    GitError
  }

  private sealed record AncestorCheckOutcome(AncestorCheckStatus AncestorCheckStatus, string? Detail);

  private enum TagPinStatus
  {
    NoTag,
    Match,
    Mismatch,
    GitError
  }

  private sealed record TagPinOutcome(TagPinStatus TagPinStatus, string? TagCommit, string? HeadCommit, string? Detail);

  internal enum LocateRunStatus
  {
    Found,
    GhUnavailable,
    GhFailed,
    NoMatchingRun
  }

  internal sealed record LocateRunOutcome(LocateRunStatus LocateRunStatus, string HeadSha, IReadOnlyList<CiRunSummary> CandidateRuns, string? Detail);

  internal enum DownloadArtifactStatus
  {
    Downloaded,
    Exhausted
  }

  internal sealed record DownloadArtifactOutcome(DownloadArtifactStatus DownloadArtifactStatus, CiRunSummary? CiRunSummary, string? ArtifactName, IReadOnlyList<ExpiredArtifactEncounter> ExpiredEncounters);

  internal sealed record ExpiredArtifactEncounter(long RunId, string Event, IReadOnlyList<string> ArtifactNames);

  internal sealed record AttestationStepResult(bool ShouldAbort, string? RepeatAdvisory);
}
