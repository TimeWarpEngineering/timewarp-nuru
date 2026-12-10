#region Purpose
// Log lines and the job summary for the green-key ledger.
#endregion

#region Design
// Lines say mode=skip. A run that skips says skip=yes; a master hit that only builds and packs says
// skip=pack-only. A tally must not read the old shadow=log-only lines as skips. false_skip=true is a
// hit whose full run then failed. key-skipped, key-skip-failed, pack-only, path-skipped, and cancelled
// are rate=out and false_skip=false. rate=in is a run that spent build and test minutes (succeeded or failed).
// End-of-run pipeline value: a cancelled stage wins, and a skip whose carry step failed is
// KeySkipFailed. Any pipeline value the end line does not accept becomes Failed, the one value
// that can mark a false skip. Only succeeded and failed runs have wall minutes. FormatActed is
// used instead of FormatWould for a hit the workflow acts on; it returns null when the earlier
// result is not a hit. A skip line names the trusted marker and, on master, the run whose
// Packages-* it carries.
// Error strings are stripped of bearer tokens before they reach a log line or the job summary.
#endregion

namespace DevCli;

internal static class GreenKeyLog
{
  internal const string Succeeded = "succeeded";

  internal const string Failed = "failed";

  internal const string PathSkipped = "path-skipped";

  internal const string Cancelled = "cancelled";

  internal const string KeySkipped = "key-skipped";

  internal const string KeySkipFailed = "key-skip-failed";

  internal const string PackOnlyFailed = "pack-only-failed";

  internal const string RunFull = "full";

  internal const string RunSkip = "skip";

  internal const string RunPackOnly = "pack-only";

  private const string FormatId = GreenKeyManifest.FormatId;

  private static string Mode => GreenKeyShadow.Enabled ? " shadow=log-only" : " mode=skip";

  private static readonly Regex SecretRegex = new(
    @"(sig|token|password|Bearer)(\s*[=: ]\s*)([^&\s]+)",
    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
    TimeSpan.FromSeconds(1));

  internal static string FormatObservation(
    GreenKeyDisposition greenKeyDisposition,
    string reason,
    string key,
    string runId,
    string commit,
    string? lookup,
    GreenKeyMarker? greenKeyMarker)
  {
    ArgumentNullException.ThrowIfNull(reason);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    string writer = greenKeyDisposition == GreenKeyDisposition.Candidate ? "yes" : "no";
    if (greenKeyDisposition == GreenKeyDisposition.Excluded)
    {
      return FormatId + Mode + " outcome=excluded reason=" + One(reason)
        + " key=" + One(key) + " run=" + One(runId) + " commit=" + One(commit);
    }

    if (greenKeyMarker is not null)
    {
      return FormatId + Mode + " outcome=hit key=" + One(key)
        + " run=" + One(runId) + " commit=" + One(commit)
        + " marker_run=" + greenKeyMarker.RunId.ToString(CultureInfo.InvariantCulture)
        + " marker_commit=" + One(greenKeyMarker.Commit)
        + " marker_artifact=" + greenKeyMarker.ArtifactId.ToString(CultureInfo.InvariantCulture)
        + " writer=" + writer;
    }

    string lookupText = string.IsNullOrWhiteSpace(lookup) ? "ok" : One(lookup);
    return FormatId + Mode + " outcome=miss key=" + One(key)
      + " run=" + One(runId) + " commit=" + One(commit)
      + " lookup=" + lookupText + " writer=" + writer;
  }

  internal static string FormatDetail(string sdk, string runnerImage, int imageCount, int treeCount)
  {
    ArgumentNullException.ThrowIfNull(sdk);
    ArgumentNullException.ThrowIfNull(runnerImage);
    return FormatId + " detail sdk=" + One(sdk)
      + " runner=" + One(runnerImage)
      + " images=" + imageCount.ToString(CultureInfo.InvariantCulture)
      + " tree_entries=" + treeCount.ToString(CultureInfo.InvariantCulture);
  }

  internal static string FormatError(string? error, string runId, string commit)
  {
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    return FormatId + Mode + " outcome=error error=" + One(Redact(error))
      + " run=" + One(runId) + " commit=" + One(commit);
  }

  internal static string FormatWould(string would, string reason, string key, string runId, string commit, long? carryRunId)
  {
    ArgumentNullException.ThrowIfNull(would);
    ArgumentNullException.ThrowIfNull(reason);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    string line = FormatId + Mode + " would=" + One(would) + " reason=" + One(reason)
      + " key=" + One(key) + " run=" + One(runId) + " commit=" + One(commit);
    if (carryRunId is long carry)
    {
      line += " carry_run=" + carry.ToString(CultureInfo.InvariantCulture);
    }

    return line;
  }

  internal static GreenKeyRunKind RunKindFromWould(string would) => would switch
  {
    RunSkip => GreenKeyRunKind.Skip,
    RunPackOnly => GreenKeyRunKind.PackOnly,
    _ => GreenKeyRunKind.Full
  };

  internal static string RunKindName(GreenKeyRunKind greenKeyRunKind) => greenKeyRunKind switch
  {
    GreenKeyRunKind.Skip => RunSkip,
    GreenKeyRunKind.PackOnly => RunPackOnly,
    _ => RunFull
  };

  internal static string? FormatActed(
    GreenKeyRunKind greenKeyRunKind,
    string reason,
    string key,
    string runId,
    string commit,
    GreenKeyMarker? greenKeyMarker,
    long? carryRunId,
    string earlier)
  {
    ArgumentNullException.ThrowIfNull(reason);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    ArgumentNullException.ThrowIfNull(earlier);
    if (!string.Equals(earlier, "hit", StringComparison.Ordinal))
    {
      return null;
    }

    if (greenKeyRunKind == GreenKeyRunKind.Skip && greenKeyMarker is not null)
    {
      return FormatSkip(key, runId, commit, greenKeyMarker, carryRunId, null);
    }

    if (greenKeyRunKind == GreenKeyRunKind.PackOnly && greenKeyMarker is not null)
    {
      return FormatPackOnly(key, runId, commit, greenKeyMarker, reason);
    }

    return FormatSkipDeclined(key, runId, commit, reason);
  }

  internal static string FormatSkip(
    string key,
    string runId,
    string commit,
    GreenKeyMarker trustedGreenKeyMarker,
    long? carryRunId,
    string? carryArtifact)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    ArgumentNullException.ThrowIfNull(trustedGreenKeyMarker);
    string line = FormatId + " skip=yes key=" + One(key)
      + " run=" + One(runId) + " commit=" + One(commit)
      + " trusted_run=" + trustedGreenKeyMarker.RunId.ToString(CultureInfo.InvariantCulture)
      + " trusted_commit=" + One(trustedGreenKeyMarker.Commit);
    if (carryRunId is long carry)
    {
      line += " carry_run=" + carry.ToString(CultureInfo.InvariantCulture);
      if (!string.IsNullOrWhiteSpace(carryArtifact))
      {
        line += " carry_artifact=" + One(carryArtifact);
      }
    }

    return line;
  }

  internal static string FormatPackOnly(string key, string runId, string commit, GreenKeyMarker trustedGreenKeyMarker, string carry)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    ArgumentNullException.ThrowIfNull(trustedGreenKeyMarker);
    ArgumentNullException.ThrowIfNull(carry);
    return FormatId + " skip=pack-only key=" + One(key)
      + " run=" + One(runId) + " commit=" + One(commit)
      + " trusted_run=" + trustedGreenKeyMarker.RunId.ToString(CultureInfo.InvariantCulture)
      + " trusted_commit=" + One(trustedGreenKeyMarker.Commit)
      + " carry=" + One(carry);
  }

  internal static string FormatSkipDeclined(string key, string runId, string commit, string reason)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    ArgumentNullException.ThrowIfNull(reason);
    return FormatId + " skip=no reason=" + One(reason)
      + " key=" + One(key) + " run=" + One(runId) + " commit=" + One(commit);
  }

  internal static string PipelineFor(string? runKind, string? stageResult, string? carryResult)
  {
    if (string.Equals(stageResult, Cancelled, StringComparison.Ordinal))
    {
      return Cancelled;
    }

    bool stageOk = string.Equals(stageResult, "success", StringComparison.Ordinal)
      || string.Equals(stageResult, Succeeded, StringComparison.Ordinal);
    if (string.Equals(runKind, RunSkip, StringComparison.Ordinal))
    {
      return string.Equals(carryResult, "failure", StringComparison.Ordinal) ? KeySkipFailed : KeySkipped;
    }

    if (string.Equals(runKind, RunPackOnly, StringComparison.Ordinal))
    {
      return stageOk ? RunPackOnly : PackOnlyFailed;
    }

    return stageOk ? Succeeded : Failed;
  }

  internal static string FormatPipelineEnd(string earlier, string pipeline, string key, string runId, string commit)
  {
    ArgumentNullException.ThrowIfNull(earlier);
    ArgumentNullException.ThrowIfNull(pipeline);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    bool falseSkip = string.Equals(earlier, "hit", StringComparison.Ordinal)
      && string.Equals(pipeline, Failed, StringComparison.Ordinal);
    bool counts = CountsTowardHitRate(pipeline);
    return FormatId + " pipeline=" + One(pipeline)
      + " earlier=" + One(earlier)
      + " false_skip=" + (falseSkip ? "true" : "false")
      + " rate=" + (counts ? "in" : "out")
      + " key=" + One(key)
      + " run=" + One(runId)
      + " commit=" + One(commit);
  }

  internal static string NormalizePipeline(string? pipeline) =>
    pipeline is Succeeded or Failed or PathSkipped or Cancelled
      or KeySkipped or KeySkipFailed or RunPackOnly or PackOnlyFailed
      ? pipeline
      : Failed;

  internal static bool CountsTowardHitRate(string pipeline) =>
    string.Equals(pipeline, Succeeded, StringComparison.Ordinal)
    || string.Equals(pipeline, Failed, StringComparison.Ordinal);

  internal static string FormatMarkerWrite(string status, string key, string runId, string commit, string? detail)
  {
    ArgumentNullException.ThrowIfNull(status);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    return FormatId + " marker-write=" + One(status)
      + " key=" + One(key)
      + " run=" + One(runId)
      + " commit=" + One(commit)
      + (string.IsNullOrWhiteSpace(detail) ? "" : " " + One(detail));
  }

  internal static string FormatSummary(string observationLine, string? pipelineLine)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append("### Green-key ledger\n\n");
    stringBuilder.Append("- `").Append(observationLine).Append("`\n");
    if (!string.IsNullOrWhiteSpace(pipelineLine))
    {
      stringBuilder.Append("- `").Append(pipelineLine).Append("`\n");
    }

    stringBuilder.Append('\n');
    return stringBuilder.ToString();
  }

  internal static string Redact(string? text)
  {
    if (string.IsNullOrEmpty(text))
    {
      return "";
    }

    string shortened = text.Length <= 300 ? text : text[..300];
    return SecretRegex.Replace(shortened, "$1$2<redacted>");
  }

  private static string One(string value) => GreenKeyManifest.OneLine(value);
}
