#region Purpose
// Phase-2 skip rule: whether a run may skip or pack only, the force trailer, and which green runs can carry Packages-*.
#endregion

#region Design
// A run may skip only when it is a same-repo candidate, the key hit, and the head commit does not carry
// `Green-Key: full-run`. On a master push the carry is required: skip only when a green run for the key
// still has a live Packages-* artifact. Otherwise the master run packs only (it builds this commit and
// does not retest). Pull request runs never upload Packages-*, so a pull request hit skips with nothing
// to carry. Carry probes read master rows only. A pull-request marker has no Packages-* and must not
// consume the probe limit. GreenKeyShadow.Enabled false means the workflow acts on this decision.
// The key does not hash the attestation git note, so a skip still runs attestation.
// GreenKeyShadow.Enabled is a property, not a const: a const false makes the full-run branch
// unreachable to the compiler. When Enabled is true the effective kind is forced to Full (log
// only). Artifact rows use the short branch name master, not refs/heads/master, and only a push to
// refs/heads/master uploads Packages-*.
// Phase-2 kind: a miss, a non-candidate, or the force trailer is Full. A candidate hit off master
// is Skip. On a master push, carried true is Skip and false is PackOnly. Skip runs attestation
// only and, on master, republishes the carried Packages-*. PackOnly builds and packs without
// testing.
#endregion

namespace DevCli;

internal static class GreenKeySkip
{
  internal const string ForceTrailerKey = "Green-Key";

  internal const string ForceTrailerValue = "full-run";

  internal const string PackagesPrefix = "Packages-";

  internal const string MasterBranchName = "master";

  internal static bool ShouldSkipPipeline(GreenKeyDisposition greenKeyDisposition, bool hit, bool forceFullRun) =>
    greenKeyDisposition == GreenKeyDisposition.Candidate && hit && !forceFullRun;

  internal static GreenKeyRunKind RunKind(
    GreenKeyDisposition greenKeyDisposition,
    bool hit,
    bool forceFullRun,
    bool masterPush,
    bool carried)
  {
    if (!ShouldSkipPipeline(greenKeyDisposition, hit, forceFullRun))
    {
      return GreenKeyRunKind.Full;
    }

    if (!masterPush || carried)
    {
      return GreenKeyRunKind.Skip;
    }

    return GreenKeyRunKind.PackOnly;
  }

  internal static bool IsForceFullRun(string? trailerValues)
  {
    if (string.IsNullOrWhiteSpace(trailerValues))
    {
      return false;
    }

    foreach (string line in trailerValues.Split('\n'))
    {
      if (string.Equals(line.Trim(), ForceTrailerValue, StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }

  internal static bool IsMasterPush(string? eventName, string? githubRef) =>
    string.Equals(eventName, "push", StringComparison.Ordinal)
    && string.Equals(githubRef, "refs/heads/" + MasterBranchName, StringComparison.Ordinal);

  internal static IReadOnlyList<long> CarryCandidateRuns(IEnumerable<GreenKeyArtifactRow> rows)
  {
    ArgumentNullException.ThrowIfNull(rows);
    List<(long RunId, DateTimeOffset Created)> live = [];
    foreach (GreenKeyArtifactRow greenKeyArtifactRow in rows)
    {
      if
      (
        !string.Equals(greenKeyArtifactRow.HeadBranch, MasterBranchName, StringComparison.Ordinal)
        || greenKeyArtifactRow.Expired
        || greenKeyArtifactRow.RunId is not long runId
        || runId <= 0
      )
      {
        continue;
      }

      DateTimeOffset created = DateTimeOffset.MinValue;
      if (greenKeyArtifactRow.CreatedAt is not null
        && DateTimeOffset.TryParse(greenKeyArtifactRow.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
      {
        created = parsed;
      }

      live.Add((runId, created));
    }

    return
    [
      .. live
        .OrderByDescending(entry => entry.Created)
        .ThenByDescending(entry => entry.RunId)
        .Select(entry => entry.RunId)
        .Distinct()
    ];
  }

  internal static bool HasLivePackagesArtifact(string? artifactsJson)
  {
    if (string.IsNullOrWhiteSpace(artifactsJson))
    {
      return false;
    }

    try
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(artifactsJson);
      if (!jsonDocument.RootElement.TryGetProperty("artifacts", out JsonElement artifacts)
        || artifacts.ValueKind != JsonValueKind.Array)
      {
        return false;
      }

      foreach (JsonElement artifact in artifacts.EnumerateArray())
      {
        string? name = GreenKeyEvent.JsonText(artifact, "name");
        bool expired = artifact.TryGetProperty("expired", out JsonElement expiredElement)
          && expiredElement.ValueKind == JsonValueKind.True;
        if (!expired && name?.StartsWith(PackagesPrefix, StringComparison.Ordinal) == true)
        {
          return true;
        }
      }
    }
    catch (JsonException)
    {
      return false;
    }

    return false;
  }
}

internal enum GreenKeyRunKind
{
  Full,

  Skip,

  PackOnly
}

internal static class GreenKeyShadow
{
  internal static bool Enabled => false;

  internal static GreenKeyRunKind Effective(GreenKeyRunKind greenKeyRunKind) =>
    Enabled ? GreenKeyRunKind.Full : greenKeyRunKind;
}
