#region Purpose
// Pure logic + DTOs for release-mode artifact promotion: locate the CI run that
// tested the tag's exact commit, pick its Packages-* artifact, and verify the
// downloaded .nupkg set against the derived packable set before anything is
// pushed. No process
// execution here — gh/git orchestration stays in workflow-command.cs so this
// file is testable without invoking gh.
#endregion
#region Design
// OrderCandidateRuns: `gh run list --json databaseId,event,headSha,createdAt`
// returns every recent run regardless of commit, so callers must filter to the
// tag's headSha first. `pull_request`-event runs are excluded from candidacy
// OUTRIGHT, not merely deprioritized: a pull_request run checks out GitHub's
// synthetic merge ref (refs/pull/N/merge, HEAD merged into the target branch),
// so its build/test artifacts come from a DIFFERENT tree than the commit named
// by its own reported headSha — that headSha match is real but the artifact
// content is not "this exact commit, tested." (Dormant today: this repo's
// merge-commit-only + enforce_admins policy means a pull_request run's
// reported headSha never collides with the resulting push run's headSha in
// practice — but candidacy must not depend on that external, unstated repo
// config; the exclusion holds regardless.) Among the remaining (push/release)
// matches, a push-event run (ordinary master-merge CI) is preferred over a
// release-event run at the SAME sha — a release-event run only re-runs the
// same pipeline and once uploaded its own rebuilt
// (untested-by-a-separate-step) artifact; the push run is the one that ran the
// full pr pipeline (build -> verify-samples -> test) against this exact commit.
// createdAt is an RFC3339 string such as `2026-06-15T14:34:37Z`; ordinal string
// comparison sorts these chronologically without a DateTime parse, so
// newest-first is a plain ordinal descending sort. databaseId desc is the final
// tiebreaker for any remaining tie (two runs can share a createdAt second).
//
// SelectPackagesArtifact: workflow.yml uploads the nupkg set as
// `Packages-{run_number}` (green master push only). "Packages-" is an Ordinal
// prefix match — GitHub Actions artifacts expire after the retention-days limit or are
// deleted by keep-last-two prune of older Packages-*. An expired artifact is
// still listed by the REST API with expired=true and cannot be downloaded; a
// pruned artifact is simply gone. Multiple non-expired matches (should not
// normally happen for one run, but the type does not forbid it) resolve to the
// highest-Id artifact deterministically. If every "Packages-*" match is
// expired, that is a distinct outcome (Expired, with the names) from no match
// at all (NoneMatching) — the caller's abort message differs (expiry needs
// "re-run CI" guidance; NoneMatching means this run never uploaded one or the
// blob was pruned, so the caller should keep walking candidates).
//
// VerifyPackageSet: mirrors the push step's existing cross-check
// (PushPackagesAsync) but runs against the DOWNLOADED artifact contents rather
// than a fresh `dotnet pack` output. Expected file names are
// "{PackageId}.{version}.nupkg" per project in the derived packable set
// (Ordinal). Missing = expected names absent from the actual set (the CI run's
// artifact predates a since-added package, or something went wrong uploading
// it). Unexpected = ANY .nupkg in the actual set not exactly matching an
// expected name, regardless of why — a stray package, a leftover from a
// renamed project, or the same PackageId at a stale version (the CI run
// predates the version bump) all count; the caller does not need to
// distinguish which, since all of them mean "these exact bytes must not ship
// under this version."
//
// DescribeUnreleasableRun: `dev release` step 8 used to
// accept the first OrderCandidateRuns match at a commit as "green". A
// workflow_dispatch probe run (OIDC login only, no build, no pack) passes that
// filter, so the guard targeted a commit the release event could not promote
// (locate-run finds the run, download-artifact finds no Packages-*). A run now
// counts for the release target only when SelectPackagesArtifact returns Found
// on its artifact list: the same rule the Actions-side download step applies,
// so the local guard and the release pipeline agree on what "green" means. The
// check is on the artifact, not the event or dispatch inputs: it also covers a
// run cancelled after test but before upload, a pruned artifact, and an
// expired one. The return value is the operator-facing skip line (run id,
// event, reason) or null when the run is usable.
#endregion

namespace DevCli;

internal sealed class CiRunSummary
{
  [System.Text.Json.Serialization.JsonPropertyName("databaseId")]
  public long DatabaseId { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("event")]
  public string Event { get; init; } = "";

  [System.Text.Json.Serialization.JsonPropertyName("headSha")]
  public string HeadSha { get; init; } = "";

  [System.Text.Json.Serialization.JsonPropertyName("createdAt")]
  public string CreatedAt { get; init; } = "";
}

internal sealed class RunArtifact
{
  [System.Text.Json.Serialization.JsonPropertyName("id")]
  public long Id { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("name")]
  public string Name { get; init; } = "";

  [System.Text.Json.Serialization.JsonPropertyName("expired")]
  public bool Expired { get; init; }
}

internal sealed class RunArtifactListResponse
{
  [System.Text.Json.Serialization.JsonPropertyName("artifacts")]
  public IReadOnlyList<RunArtifact> Artifacts { get; init; } = [];
}

internal enum PackagesArtifactStatus
{
  Found,
  NoneMatching,
  Expired
}

internal sealed record PackagesArtifactOutcome(PackagesArtifactStatus PackagesArtifactStatus, RunArtifact? RunArtifact, IReadOnlyList<string> ExpiredNames);

internal sealed record PackageSetVerification(IReadOnlyList<string> Missing, IReadOnlyList<string> Unexpected)
{
  public bool IsMatch => Missing.Count == 0 && Unexpected.Count == 0;
}

internal static class CiRunPromotion
{
  public static IReadOnlyList<CiRunSummary> OrderCandidateRuns(IReadOnlyList<CiRunSummary> runs, string headSha)
  {
    ArgumentNullException.ThrowIfNull(runs);
    ArgumentNullException.ThrowIfNull(headSha);

    return
    [
      .. runs
        .Where(ciRunSummary => string.Equals(ciRunSummary.HeadSha, headSha, StringComparison.Ordinal) && !string.Equals(ciRunSummary.Event, "pull_request", StringComparison.Ordinal))
        .OrderBy(ciRunSummary => string.Equals(ciRunSummary.Event, "push", StringComparison.Ordinal) ? 0 : 1)
        .ThenByDescending(ciRunSummary => ciRunSummary.CreatedAt, StringComparer.Ordinal)
        .ThenByDescending(ciRunSummary => ciRunSummary.DatabaseId)
    ];
  }

  public static PackagesArtifactOutcome SelectPackagesArtifact(IReadOnlyList<RunArtifact> artifacts)
  {
    ArgumentNullException.ThrowIfNull(artifacts);

    List<RunArtifact> matching = [.. artifacts.Where(runArtifact => runArtifact.Name.StartsWith("Packages-", StringComparison.Ordinal))];

    if (matching.Count == 0)
    {
      return new PackagesArtifactOutcome(PackagesArtifactStatus.NoneMatching, null, []);
    }

    List<RunArtifact> live = [.. matching.Where(runArtifact => !runArtifact.Expired)];

    if (live.Count > 0)
    {
      RunArtifact bestRunArtifact = live.OrderByDescending(runArtifact => runArtifact.Id).First();
      return new PackagesArtifactOutcome(PackagesArtifactStatus.Found, bestRunArtifact, []);
    }

    return new PackagesArtifactOutcome(PackagesArtifactStatus.Expired, null, [.. matching.Select(runArtifact => runArtifact.Name)]);
  }

  public static string? DescribeUnreleasableRun(CiRunSummary ciRunSummary, IReadOnlyList<RunArtifact> artifacts)
  {
    ArgumentNullException.ThrowIfNull(ciRunSummary);
    ArgumentNullException.ThrowIfNull(artifacts);

    PackagesArtifactOutcome packagesArtifactOutcome = SelectPackagesArtifact(artifacts);

    string? reason = packagesArtifactOutcome.PackagesArtifactStatus switch
    {
      PackagesArtifactStatus.Found => null,
      PackagesArtifactStatus.Expired => $"Packages-* artifact expired: {string.Join(", ", packagesArtifactOutcome.ExpiredNames)}",
      _ => "no Packages-* artifact"
    };

    return reason is null ? null : $"skipped run {ciRunSummary.DatabaseId} ({ciRunSummary.Event}, {reason})";
  }

  public static PackageSetVerification VerifyPackageSet(IReadOnlyList<string> actualFileNames, IReadOnlyList<PackableProject> projects, string version)
  {
    ArgumentNullException.ThrowIfNull(actualFileNames);
    ArgumentNullException.ThrowIfNull(projects);
    ArgumentNullException.ThrowIfNull(version);

    HashSet<string> actualSet = new(actualFileNames, StringComparer.Ordinal);
    HashSet<string> expectedSet = [with(StringComparer.Ordinal)];

    List<string> missing = [];
    foreach (PackableProject packableProject in projects)
    {
      string expectedFileName = $"{packableProject.PackageId}.{version}.nupkg";
      expectedSet.Add(expectedFileName);

      if (!actualSet.Contains(expectedFileName))
      {
        missing.Add(expectedFileName);
      }
    }

    List<string> unexpected = [.. actualFileNames.Where(fileName => !expectedSet.Contains(fileName))];

    return new PackageSetVerification(missing, unexpected);
  }
}
