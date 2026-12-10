#region Purpose
// Green-key bracket for dev workflow: compute and look up the key, log the phase-2 decision, and stage a marker after a full success.
#endregion

#region Design
// Observe logs the key and writes green_key_run (full, skip, or pack-only) for the workflow.
// GreenKeyShadow.Effective forces full while the shadow flag is on. A marker is staged only after
// a same-repo candidate's full pipeline succeeded. A skip and a pack-only run do not stage one:
// they did not retest. Forks, path-filter skips, and excluded events stage nothing.
// Lookup uses gh api. A run step has no ACTIONS_RUNTIME_TOKEN, so this type does not call the
// artifact service. Observe never throws: a failure is outcome=error, green_key_run=full, and exit stays 0.
// Finish: the end line for the ci job reads the observe job outputs from the environment and does
// not recompute the key, because this job runner may not match the one that hashed it. Finish is
// idempotent per workflow invocation, and the pipeline argument is a GreenKeyLog pipeline value.
// The stage result Detail is a short status, never a URL or token. Lookup is ok, failed or
// unavailable.
#endregion

namespace DevCli;

internal static partial class GreenKeyLedger
{
  private const int CarryRunLimit = 8;

  internal static async Task<GreenKeyObservation> ObserveAsync(
    ITerminal terminal,
    bool releaseMode,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    string runId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local";
    string commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "";
    try
    {
      return await ObserveCoreAsync(terminal, releaseMode, runId, commit, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception)
    {
      if (string.IsNullOrWhiteSpace(commit))
      {
        commit = "unknown";
      }

      string line = GreenKeyLog.FormatError(exception.Message, runId, commit);
      string would = GreenKeyLog.FormatWould("full", "error", "", runId, commit, null);
      terminal.WriteLine(line);
      terminal.WriteLine(would);
      AppendSummary(GreenKeyLog.FormatSummary(line, would));
      await WriteOutputsAsync("", writer: false, "error", GreenKeyLog.RunFull, null, cancellationToken)
        .ConfigureAwait(false);
      return new GreenKeyObservation
      {
        Key = "",
        RunId = runId,
        Commit = commit,
        GreenKeyDisposition = GreenKeyDisposition.Excluded,
        Earlier = "error",
        AllowWrite = false,
        ObservationLine = line
      };
    }
  }

  internal static void Finish(ITerminal terminal, GreenKeyObservation greenKeyObservation, string pipeline)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(greenKeyObservation);
    ArgumentNullException.ThrowIfNull(pipeline);
    if (greenKeyObservation.Completed)
    {
      return;
    }

    greenKeyObservation.Completed = true;
    try
    {
      string end = GreenKeyLog.FormatPipelineEnd(
        greenKeyObservation.Earlier,
        pipeline,
        greenKeyObservation.Key,
        greenKeyObservation.RunId,
        greenKeyObservation.Commit);
      terminal.WriteLine(end);
      AppendSummary(GreenKeyLog.FormatSummary(greenKeyObservation.ObservationLine, end));

      bool fullSuccess = string.Equals(pipeline, GreenKeyLog.Succeeded, StringComparison.Ordinal);
      bool write = fullSuccess && greenKeyObservation.AllowWrite && GreenKeyManifest.IsKey(greenKeyObservation.Key);
      if (!write)
      {
        string reason;
        if (fullSuccess)
        {
          reason = "reason=not-a-writer";
        }
        else if (string.Equals(pipeline, GreenKeyLog.Failed, StringComparison.Ordinal))
        {
          reason = "reason=pipeline-failed";
        }
        else
        {
          reason = "reason=" + pipeline;
        }

        terminal.WriteLine(GreenKeyLog.FormatMarkerWrite(
          "skipped",
          greenKeyObservation.Key,
          greenKeyObservation.RunId,
          greenKeyObservation.Commit,
          reason));
        return;
      }

      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        terminal.WriteLine(GreenKeyLog.FormatMarkerWrite(
          "failed",
          greenKeyObservation.Key,
          greenKeyObservation.RunId,
          greenKeyObservation.Commit,
          "reason=no-repository-root"));
        return;
      }

      GreenKeyStageResult stagedGreenKeyStageResult = Stage(repoRoot, greenKeyObservation.Key, greenKeyObservation.RunId, greenKeyObservation.Commit);
      terminal.WriteLine(GreenKeyLog.FormatMarkerWrite(
        stagedGreenKeyStageResult.Staged ? "staged" : "failed",
        greenKeyObservation.Key,
        greenKeyObservation.RunId,
        greenKeyObservation.Commit,
        stagedGreenKeyStageResult.Detail));
    }
    catch (Exception exception)
    {
      terminal.WriteErrorLine(
        "green-key-v1 marker-write=failed error=" + GreenKeyLog.Redact(exception.Message));
    }
  }

  internal static void FinishFromEnvironment(ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    string key = Environment.GetEnvironmentVariable("GREEN_KEY") ?? "";
    string earlier = Environment.GetEnvironmentVariable("GREEN_KEY_EARLIER") ?? "";
    if (string.IsNullOrWhiteSpace(earlier))
    {
      earlier = "error";
    }

    string? runKind = Environment.GetEnvironmentVariable("GREEN_KEY_RUN");
    string pipeline = string.IsNullOrWhiteSpace(runKind)
      ? GreenKeyLog.NormalizePipeline(Environment.GetEnvironmentVariable("GREEN_KEY_PIPELINE"))
      : GreenKeyLog.PipelineFor(
        runKind,
        Environment.GetEnvironmentVariable("GREEN_KEY_STAGE"),
        Environment.GetEnvironmentVariable("GREEN_KEY_CARRY"));

    bool writer = string.Equals(
      Environment.GetEnvironmentVariable("GREEN_KEY_WRITER"),
      "true",
      StringComparison.OrdinalIgnoreCase);
    Finish(
      terminal,
      new GreenKeyObservation
      {
        Key = key,
        RunId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local",
        Commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "unknown",
        GreenKeyDisposition = writer ? GreenKeyDisposition.Candidate : GreenKeyDisposition.Excluded,
        Earlier = earlier,
        AllowWrite = writer && GreenKeyManifest.IsKey(key),
        ObservationLine = ""
      },
      pipeline);
  }

  private static async Task<GreenKeyObservation> ObserveCoreAsync(
    ITerminal terminal,
    bool releaseMode,
    string runId,
    string commit,
    CancellationToken cancellationToken)
  {
    string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
    string? githubRef = Environment.GetEnvironmentVariable("GITHUB_REF");
    string? repository = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
    string? eventJson = ReadEventJson();
    string? headRepository = GreenKeyEvent.TryReadHeadRepository(eventJson);
    GreenKeyDisposition greenKeyDisposition = GreenKeyEvent.Classify(
      eventName,
      githubRef,
      repository,
      headRepository,
      releaseMode,
      out string reason);

    string? repoRoot = Git.FindRoot();
    if (string.IsNullOrWhiteSpace(commit) && repoRoot is not null)
    {
      commit = await HeadShaAsync(repoRoot, cancellationToken).ConfigureAwait(false);
    }

    if (string.IsNullOrWhiteSpace(commit))
    {
      commit = "unknown";
    }

    if (repoRoot is null)
    {
      return await LogFailureAsync(terminal, "repository-root", runId, commit, greenKeyDisposition, cancellationToken)
        .ConfigureAwait(false);
    }

    string sdk = await SdkVersionAsync(cancellationToken).ConfigureAwait(false);
    string runner = await RunnerImageAsync(cancellationToken).ConfigureAwait(false);
    List<string> tags = ReadImagePulls(repoRoot);
    IReadOnlyList<string> imageLines = tags.Count == 0
      ? []
      : GreenKeyRunnerImage.ImageLines(tags, await ResolveDigestsAsync(tags, cancellationToken).ConfigureAwait(false));
    CommandOutput listedCommandOutput = await Shell.Builder("git")
      .WithArguments("ls-tree", "-r", "HEAD")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);
    if (listedCommandOutput.ExitCode != 0)
    {
      return await LogFailureAsync(terminal, "git-ls-tree", runId, commit, greenKeyDisposition, cancellationToken)
        .ConfigureAwait(false);
    }

    GreenKeyComputation computedGreenKeyComputation = GreenKeyTree.FromLsTree(listedCommandOutput.Stdout, sdk, runner, imageLines);
    GreenKeyMarker? greenKeyMarker = null;
    IReadOnlyList<GreenKeyArtifactRow> rows = [];
    string? lookup = null;
    string earlier;
    if (greenKeyDisposition == GreenKeyDisposition.Excluded)
    {
      earlier = "excluded";
    }
    else if (string.IsNullOrWhiteSpace(repository))
    {
      lookup = "unavailable";
      earlier = "miss";
    }
    else
    {
      GreenKeyLookup foundGreenKeyLookup = await FindAsync(repository, repoRoot, computedGreenKeyComputation.Key, cancellationToken).ConfigureAwait(false);
      lookup = foundGreenKeyLookup.Lookup;
      greenKeyMarker = foundGreenKeyLookup.GreenKeyMarker;
      rows = foundGreenKeyLookup.Rows;
      earlier = greenKeyMarker is null ? "miss" : "hit";
    }

    (string would, string wouldReason, long? carryRun) = await PredictAsync(
      greenKeyDisposition,
      reason,
      earlier,
      eventName,
      githubRef,
      repository,
      repoRoot,
      eventJson,
      commit,
      rows,
      cancellationToken).ConfigureAwait(false);

    GreenKeyRunKind effectiveGreenKeyRunKind = GreenKeyShadow.Effective(GreenKeyLog.RunKindFromWould(would));
    string? acted = GreenKeyShadow.Enabled
      ? null
      : GreenKeyLog.FormatActed(effectiveGreenKeyRunKind, wouldReason, computedGreenKeyComputation.Key, runId, commit, greenKeyMarker, carryRun, earlier);
    string decision = acted ?? GreenKeyLog.FormatWould(would, wouldReason, computedGreenKeyComputation.Key, runId, commit, carryRun);
    string line = GreenKeyLog.FormatObservation(greenKeyDisposition, reason, computedGreenKeyComputation.Key, runId, commit, lookup, greenKeyMarker);
    terminal.WriteLine(line);
    terminal.WriteLine(GreenKeyLog.FormatDetail(sdk, runner, imageLines.Count, computedGreenKeyComputation.TreeCount));
    terminal.WriteLine(decision);
    AppendSummary(GreenKeyLog.FormatSummary(line, decision));

    bool allowWrite = greenKeyDisposition == GreenKeyDisposition.Candidate && GreenKeyManifest.IsKey(computedGreenKeyComputation.Key);
    long? carryOutput = effectiveGreenKeyRunKind == GreenKeyRunKind.Skip ? carryRun : null;
    await WriteOutputsAsync(
      computedGreenKeyComputation.Key,
      allowWrite,
      earlier,
      GreenKeyLog.RunKindName(effectiveGreenKeyRunKind),
      carryOutput,
      cancellationToken).ConfigureAwait(false);
    return new GreenKeyObservation
    {
      Key = computedGreenKeyComputation.Key,
      RunId = runId,
      Commit = commit,
      GreenKeyDisposition = greenKeyDisposition,
      Earlier = earlier,
      AllowWrite = allowWrite,
      ObservationLine = line
    };
  }

  private static async Task<GreenKeyObservation> LogFailureAsync(
    ITerminal terminal,
    string error,
    string runId,
    string commit,
    GreenKeyDisposition greenKeyDisposition,
    CancellationToken cancellationToken)
  {
    string line = GreenKeyLog.FormatError(error, runId, commit);
    string would = GreenKeyLog.FormatWould("full", "error", "", runId, commit, null);
    terminal.WriteLine(line);
    terminal.WriteLine(would);
    AppendSummary(GreenKeyLog.FormatSummary(line, would));
    await WriteOutputsAsync("", writer: false, "error", GreenKeyLog.RunFull, null, cancellationToken)
      .ConfigureAwait(false);
    return new GreenKeyObservation
    {
      Key = "",
      RunId = runId,
      Commit = commit,
      GreenKeyDisposition = greenKeyDisposition,
      Earlier = "error",
      AllowWrite = false,
      ObservationLine = line
    };
  }

  private static async Task<(string Would, string Reason, long? CarryRun)> PredictAsync(
    GreenKeyDisposition greenKeyDisposition,
    string reason,
    string earlier,
    string? eventName,
    string? githubRef,
    string? repository,
    string repoRoot,
    string? eventJson,
    string commit,
    IReadOnlyList<GreenKeyArtifactRow> rows,
    CancellationToken cancellationToken)
  {
    if (greenKeyDisposition != GreenKeyDisposition.Candidate)
    {
      return ("full", reason, null);
    }

    if (!string.Equals(earlier, "hit", StringComparison.Ordinal))
    {
      string missReason = string.Equals(earlier, "error", StringComparison.Ordinal) ? "error" : "miss";
      return ("full", missReason, null);
    }

    ForceRead forceRead = await ReadForceAsync(eventName, eventJson, repoRoot, commit, cancellationToken).ConfigureAwait(false);
    if (forceRead == ForceRead.Unreadable)
    {
      return ("full", "trailer-unreadable", null);
    }

    if (forceRead == ForceRead.FullRun)
    {
      return ("full", "force-trailer", null);
    }

    if (!GreenKeySkip.IsMasterPush(eventName, githubRef))
    {
      return ("skip", "hit", null);
    }

    return await PredictMasterCarryAsync(repository, repoRoot, rows, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<(string Would, string Reason, long? CarryRun)> PredictMasterCarryAsync(
    string? repository,
    string repoRoot,
    IReadOnlyList<GreenKeyArtifactRow> rows,
    CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(repository))
    {
      return ("full", "carry-unknown", null);
    }

    IReadOnlyList<long> runs = GreenKeySkip.CarryCandidateRuns(rows);
    if (runs.Count == 0)
    {
      return ("full", "carry-unknown", null);
    }

    int probed = 0;
    foreach (long runId in runs)
    {
      if (probed >= CarryRunLimit)
      {
        break;
      }

      probed++;
      PackageProbe packageProbe = await ProbePackagesAsync(repository, repoRoot, runId, cancellationToken).ConfigureAwait(false);
      if (packageProbe == PackageProbe.Unknown)
      {
        return ("full", "carry-unknown", null);
      }

      if (packageProbe == PackageProbe.Live)
      {
        return ("skip", "carried", runId);
      }
    }

    return ("pack-only", "no-packages-to-carry", null);
  }

  private static async Task<ForceRead> ReadForceAsync(
    string? eventName,
    string? eventJson,
    string repoRoot,
    string commit,
    CancellationToken cancellationToken)
  {
    string head;
    if (string.Equals(eventName, "pull_request", StringComparison.Ordinal))
    {
      string? pullHead = GreenKeyEvent.TryReadPullRequestHeadSha(eventJson);
      if (string.IsNullOrWhiteSpace(pullHead))
      {
        return ForceRead.Unreadable;
      }

      head = pullHead;
    }
    else
    {
      if (string.IsNullOrWhiteSpace(commit) || string.Equals(commit, "unknown", StringComparison.Ordinal))
      {
        return ForceRead.Unreadable;
      }

      head = commit;
    }

    CommandOutput loggedCommandOutput;
    try
    {
      loggedCommandOutput = await Shell.Builder("git")
        .WithArguments("log", "-1", "--format=%(trailers:key=Green-Key,valueonly)", head)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return ForceRead.Unreadable;
    }

    if (loggedCommandOutput.ExitCode != 0)
    {
      return ForceRead.Unreadable;
    }

    return GreenKeySkip.IsForceFullRun(loggedCommandOutput.Stdout) ? ForceRead.FullRun : ForceRead.NotSet;
  }
}

internal sealed class GreenKeyObservation
{
  internal bool Completed { get; set; }

  internal string Key { get; init; } = "";

  internal string RunId { get; init; } = "";

  internal string Commit { get; init; } = "";

  internal GreenKeyDisposition GreenKeyDisposition { get; init; }

  internal string Earlier { get; init; } = "error";

  internal bool AllowWrite { get; init; }

  internal string ObservationLine { get; init; } = "";
}

internal readonly record struct GreenKeyLookup(
  bool StoreAvailable,
  GreenKeyMarker? GreenKeyMarker,
  string Lookup,
  IReadOnlyList<GreenKeyArtifactRow> Rows);

internal readonly record struct GreenKeyStageResult(bool Staged, string? Detail);
