#region Purpose
// Green-key bracket for dev workflow: compute and look up the key, log the phase-2 decision, and stage a marker after a full success.
#endregion

#region Design
// A hit requires a successful lookup with a repository.
// Observe logs the key and writes green_key_run (full, skip, or pack-only) for the workflow.
// A marker is staged only after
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
  internal static async Task<GreenKeyObservation> ObserveAsync(
    ITerminal terminal,
    GreenKeyPaths greenKeyPaths,
    bool releaseMode,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    string runId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local";
    string commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "";
    try
    {
      return await ObserveCoreAsync(terminal, greenKeyPaths, releaseMode, runId, commit, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception)
    {
      if (string.IsNullOrWhiteSpace(commit))
      {
        commit = "unknown";
      }

      string line = GreenKeyLog.FormatError(exception.Message, runId, commit);
      string would = GreenKeyLog.FormatWould(GreenKeyRunKind.Full, "error", "", runId, commit, null);
      terminal.WriteLine(line);
      terminal.WriteLine(would);
      AppendSummary(GreenKeyLog.FormatSummary(line, would));
      await WriteOutputsAsync("", writer: false, LookupResult.Error, GreenKeyLog.RunFull, null, cancellationToken)
        .ConfigureAwait(false);
      return new GreenKeyObservation
      {
        Key = "",
        RunId = runId,
        Commit = commit,
        GreenKeyDisposition = GreenKeyDisposition.Excluded,
        EarlierLookupResult = LookupResult.Error,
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
        greenKeyObservation.EarlierLookupResult,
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
    LookupResult lookupResult = GreenKeyLog.ParseLookupResult(Environment.GetEnvironmentVariable("GREEN_KEY_EARLIER"));
    string? greenKeyRunKind = Environment.GetEnvironmentVariable("GREEN_KEY_RUN");
    string pipeline = GreenKeyLog.PipelineFor(
      greenKeyRunKind,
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
        EarlierLookupResult = lookupResult,
        AllowWrite = writer && GreenKeyManifest.IsKey(key),
        ObservationLine = ""
      },
      pipeline);
  }

  private static async Task<GreenKeyObservation> ObserveCoreAsync(
    ITerminal terminal,
    GreenKeyPaths greenKeyPaths,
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

    GreenKeyComputation computedGreenKeyComputation = GreenKeyTree.FromLsTree(listedCommandOutput.Stdout, sdk, runner, imageLines, greenKeyPaths);
    GreenKeyMarker? greenKeyMarker = null;
    IReadOnlyList<GreenKeyArtifactRow> rows = [];
    LookupStatus lookupStatus = LookupStatus.Unavailable;
    LookupResult lookupResult;
    if (greenKeyDisposition == GreenKeyDisposition.Excluded)
    {
      lookupResult = LookupResult.Excluded;
    }
    else if (string.IsNullOrWhiteSpace(repository))
    {
      lookupResult = LookupResult.Miss;
    }
    else
    {
      GreenKeyLookup foundGreenKeyLookup = await FindAsync(repository, repoRoot, computedGreenKeyComputation.Key, cancellationToken).ConfigureAwait(false);
      lookupStatus = foundGreenKeyLookup.LookupStatus;
      greenKeyMarker = foundGreenKeyLookup.GreenKeyMarker;
      rows = foundGreenKeyLookup.Rows;
      lookupResult = greenKeyMarker is null ? LookupResult.Miss : LookupResult.Hit;
    }

    bool hit = lookupResult == LookupResult.Hit;
    bool masterPush = GreenKeySkip.IsMasterPush(eventName, githubRef);
    ForceRead forceRead = greenKeyDisposition == GreenKeyDisposition.Candidate && hit
      ? await ReadForceAsync(eventName, eventJson, repoRoot, commit, cancellationToken).ConfigureAwait(false)
      : ForceRead.NotSet;
    PackageProbe packageProbe = PackageProbe.None;
    long? carryRun = null;
    if (masterPush && GreenKeySkip.ShouldSkipPipeline(greenKeyDisposition, hit, forceRead != ForceRead.NotSet))
    {
      (packageProbe, carryRun) = await GreenKeySkip.FindCarryAsync(
        rows,
        id => ProbePackagesAsync(repository!, repoRoot, id, cancellationToken)).ConfigureAwait(false);
    }

    GreenKeyRunKind greenKeyRunKind = GreenKeySkip.RunKind(greenKeyDisposition, hit, forceRead != ForceRead.NotSet, masterPush, packageProbe);
    string decisionReason = greenKeyDisposition switch
    {
      not GreenKeyDisposition.Candidate => reason,
      _ when !hit => "miss",
      _ when forceRead == ForceRead.Unreadable => "trailer-unreadable",
      _ when forceRead == ForceRead.FullRun => "force-trailer",
      _ when !masterPush => "hit",
      _ when packageProbe == PackageProbe.Unknown => "carry-unknown",
      _ when packageProbe == PackageProbe.Live => "carried",
      _ => "no-packages-to-carry"
    };
    string decision = GreenKeyLog.FormatActed(greenKeyRunKind, decisionReason, computedGreenKeyComputation.Key, runId, commit, greenKeyMarker, carryRun, lookupResult)
      ?? GreenKeyLog.FormatWould(greenKeyRunKind, decisionReason, computedGreenKeyComputation.Key, runId, commit, carryRun);
    string line = GreenKeyLog.FormatObservation(greenKeyDisposition, reason, computedGreenKeyComputation.Key, runId, commit, lookupStatus, greenKeyMarker);
    terminal.WriteLine(line);
    terminal.WriteLine(GreenKeyLog.FormatDetail(sdk, runner, imageLines.Count, computedGreenKeyComputation.TreeCount));
    terminal.WriteLine(decision);
    AppendSummary(GreenKeyLog.FormatSummary(line, decision));

    bool allowWrite = greenKeyDisposition == GreenKeyDisposition.Candidate && GreenKeyManifest.IsKey(computedGreenKeyComputation.Key);
    long? carryOutput = greenKeyRunKind == GreenKeyRunKind.Skip ? carryRun : null;
    await WriteOutputsAsync(
      computedGreenKeyComputation.Key,
      allowWrite,
      lookupResult,
      GreenKeyLog.RunKindName(greenKeyRunKind),
      carryOutput,
      cancellationToken).ConfigureAwait(false);
    return new GreenKeyObservation
    {
      Key = computedGreenKeyComputation.Key,
      RunId = runId,
      Commit = commit,
      GreenKeyDisposition = greenKeyDisposition,
      EarlierLookupResult = lookupResult,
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
    string would = GreenKeyLog.FormatWould(GreenKeyRunKind.Full, "error", "", runId, commit, null);
    terminal.WriteLine(line);
    terminal.WriteLine(would);
    AppendSummary(GreenKeyLog.FormatSummary(line, would));
    await WriteOutputsAsync("", writer: false, LookupResult.Error, GreenKeyLog.RunFull, null, cancellationToken)
      .ConfigureAwait(false);
    return new GreenKeyObservation
    {
      Key = "",
      RunId = runId,
      Commit = commit,
      GreenKeyDisposition = greenKeyDisposition,
      EarlierLookupResult = LookupResult.Error,
      AllowWrite = false,
      ObservationLine = line
    };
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

  internal LookupResult EarlierLookupResult { get; init; } = LookupResult.Error;

  internal bool AllowWrite { get; init; }

  internal string ObservationLine { get; init; } = "";
}

internal readonly record struct GreenKeyLookup(
  GreenKeyMarker? GreenKeyMarker,
  LookupStatus LookupStatus,
  IReadOnlyList<GreenKeyArtifactRow> Rows);

internal readonly record struct GreenKeyStageResult(bool Staged, string? Detail);
