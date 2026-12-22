#region Purpose
// Workflow handler: NuGet push and the private outcome enums/records used by the release gates.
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
#endregion

namespace DevCli;

public sealed partial class WorkflowCommand
{
  internal sealed partial class Handler
  {
    private async Task PushPackagesAsync(string repoRoot, IReadOnlyList<PackableProject> projects, string? apiKey)
    {
      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");

      string? version = ReadPropsVersion(repoRoot);

      if (string.IsNullOrEmpty(version))
      {
        throw new InvalidOperationException("Could not determine version for push");
      }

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

        Terminal.WriteLine($"Pushing {packableProject.PackageId}.{version}.nupkg...");

        DotNetNuGetPushBuilder dotNetNuGetPushBuilder = DotNet.NuGet()
          .WithWorkingDirectory(repoRoot)
          .Push(nupkgPath)
          .WithSource("https://api.nuget.org/v3/index.json")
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

      Terminal.WriteLine("\nAll packages pushed successfully!");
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

    private enum DownloadArtifactStatus
    {
      Downloaded,
      Exhausted
    }

    private sealed record DownloadArtifactOutcome(DownloadArtifactStatus DownloadArtifactStatus, CiRunSummary? CiRunSummary, string? ArtifactName, IReadOnlyList<ExpiredArtifactEncounter> ExpiredEncounters);

    private sealed record ExpiredArtifactEncounter(long RunId, string Event, IReadOnlyList<string> ArtifactNames);

    private sealed record AttestationStepResult(bool ShouldAbort, string? RepeatAdvisory);
  }
}
