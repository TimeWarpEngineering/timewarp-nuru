#region Purpose
// Push the verified project set to the configured feed and support partial-publish retries.
#endregion

namespace DevCli;

internal sealed partial class ReleasePipeline
{
  private async Task PushPackagesAsync(string repoRoot, IReadOnlyList<PackableProject> projects, string version, string? apiKey)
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

      terminal.WriteLine($"Pushing {packableProject.PackageId}.{version}.nupkg...");

      DotNetNuGetPushBuilder dotNetNuGetPushBuilder = DotNet.NuGet()
        .WithWorkingDirectory(repoRoot)
        .Push(nupkgPath)
        .WithSource(feed)
        .WithSkipDuplicate();

      if (!string.IsNullOrEmpty(apiKey))
      {
        dotNetNuGetPushBuilder = dotNetNuGetPushBuilder.WithApiKey(apiKey);
      }

      int exitCode = await dotNetNuGetPushBuilder.RunAsync();

      if (exitCode != 0)
      {
        throw new InvalidOperationException($"Failed to push {packableProject.PackageId}!");
      }
    }

    terminal.WriteLine("\nAll packages pushed successfully!");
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

  private enum LocateRunStatus
  {
    Found,
    GhUnavailable,
    GhFailed,
    NoMatchingRun
  }

  private sealed record LocateRunOutcome(LocateRunStatus LocateRunStatus, string HeadSha, IReadOnlyList<CiRunSummary> CandidateRuns, string? Detail);

  internal enum DownloadArtifactStatus
  {
    Downloaded,
    Exhausted
  }

  internal sealed record DownloadArtifactOutcome(DownloadArtifactStatus DownloadArtifactStatus, CiRunSummary? CiRunSummary, string? ArtifactName, IReadOnlyList<ExpiredArtifactEncounter> ExpiredEncounters);

  internal sealed record ExpiredArtifactEncounter(long RunId, string Event, IReadOnlyList<string> ArtifactNames);

  internal sealed record AttestationStepResult(bool ShouldAbort, string? RepeatAdvisory);
}
