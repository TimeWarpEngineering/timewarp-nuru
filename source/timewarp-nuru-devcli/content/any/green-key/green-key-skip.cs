#region Purpose
// Phase-2 skip rule: whether a run may skip or pack only, the force trailer, and which green runs can carry Packages-*.
#endregion

#region Design
// A run may skip only when it is a same-repo candidate, the key hit, and the head commit does not carry
// `Green-Key: full-run`. On a master push the carry is required: skip only when a green run for the key
// still has a live Packages-* artifact. With no live packages the master run packs only (it builds this commit and
// does not retest). Pull request runs never upload Packages-*, so a pull request hit skips with nothing
// to carry. Carry probes read master rows only. A pull-request marker has no Packages-* and must not
// consume the probe limit. A failed probe requires a full run.
// The key does not hash the attestation git note, so a skip still runs attestation.
// Phase-2 kind: a miss, a non-candidate, or the force trailer is Full. A candidate hit off master
// is Skip. On a master push, PackageProbe.Live means Skip, None means PackOnly and Unknown
// means Full. Skip runs attestation and, on master, republishes the carried Packages-*.
// PackOnly builds and packs without testing.
#endregion

namespace DevCli;

internal static class GreenKeySkip
{
  private const int CarryRunLimit = 8;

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
    PackageProbe packageProbe)
  {
    if (packageProbe == PackageProbe.Unknown || !ShouldSkipPipeline(greenKeyDisposition, hit, forceFullRun))
    {
      return GreenKeyRunKind.Full;
    }

    if (!masterPush || packageProbe == PackageProbe.Live)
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
        && DateTimeOffset.TryParse(greenKeyArtifactRow.CreatedAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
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

  internal static async Task<(PackageProbe Probe, long? CarryRun)> FindCarryAsync(
    IEnumerable<GreenKeyArtifactRow> rows,
    Func<long, Task<PackageProbe>> probe)
  {
    ArgumentNullException.ThrowIfNull(probe);
    foreach (long runId in CarryCandidateRuns(rows).Take(CarryRunLimit))
    {
      PackageProbe packageProbe = await probe(runId).ConfigureAwait(false);
      if (packageProbe != PackageProbe.None)
      {
        return (packageProbe, packageProbe == PackageProbe.Live ? runId : null);
      }
    }

    return (PackageProbe.None, null);
  }

  internal static PackageProbe? CheckRunEvent(string? runEvent) => runEvent?.Trim() switch
  {
    "push" => null,
    null or "" or "null" => PackageProbe.Unknown,
    _ => PackageProbe.None
  };

  internal static PackageProbe CheckPackages(string artifactsJson, long runId)
  {
    try
    {
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(artifactsJson);
      if (jsonDocument.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object
        || !jsonDocument.RootElement.TryGetProperty("artifacts", out System.Text.Json.JsonElement artifacts)
        || artifacts.ValueKind != System.Text.Json.JsonValueKind.Array)
      {
        return PackageProbe.Unknown;
      }

      foreach (System.Text.Json.JsonElement artifact in artifacts.EnumerateArray())
      {
        if (GreenKeyMarkers.IsSameRepository(artifact, out System.Text.Json.JsonElement run)
          && run.TryGetProperty("id", out System.Text.Json.JsonElement id)
          && id.ValueKind == System.Text.Json.JsonValueKind.Number && id.TryGetInt64(out long found) && found == runId
          && artifact.TryGetProperty("expired", out System.Text.Json.JsonElement expired) && expired.ValueKind == System.Text.Json.JsonValueKind.False
          && GreenKeyEvent.JsonText(artifact, "name")?.StartsWith(PackagesPrefix, StringComparison.Ordinal) == true)
        {
          return PackageProbe.Live;
        }
      }
    }
    catch (System.Text.Json.JsonException)
    {
      return PackageProbe.Unknown;
    }

    return PackageProbe.None;
  }
}

internal enum PackageProbe
{
  None,
  Live,
  Unknown
}

internal enum GreenKeyRunKind
{
  Full,

  Skip,

  PackOnly
}
