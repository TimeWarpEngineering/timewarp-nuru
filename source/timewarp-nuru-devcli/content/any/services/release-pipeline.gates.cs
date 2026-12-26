#region Purpose
// Resolve Git and CI evidence, preserving lookup failures separately from missing evidence.
#endregion

namespace DevCli;

internal sealed partial class ReleasePipeline
{
  private static async Task<TagPinOutcome> CheckTagPinAsync(string version)
  {
    string tag = $"v{version}";

    CommandOutput verifyResultCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", "-q", "--verify", $"refs/tags/{tag}")
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (verifyResultCommandOutput.ExitCode != 0)
    {
      if (!string.IsNullOrWhiteSpace(verifyResultCommandOutput.Stderr))
      {
        return new TagPinOutcome(TagPinStatus.GitError, null, null, verifyResultCommandOutput.Stderr.Trim());
      }

      return new TagPinOutcome(TagPinStatus.NoTag, null, null, null);
    }

    CommandOutput tagCommitResultCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", $"{tag}^{{commit}}")
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (tagCommitResultCommandOutput.ExitCode != 0)
    {
      return new TagPinOutcome(TagPinStatus.GitError, null, null, tagCommitResultCommandOutput.Stderr.Trim());
    }

    CommandOutput headResultCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", "HEAD")
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (headResultCommandOutput.ExitCode != 0)
    {
      return new TagPinOutcome(TagPinStatus.GitError, null, null, headResultCommandOutput.Stderr.Trim());
    }

    string tagCommit = tagCommitResultCommandOutput.Stdout.Trim();
    string headCommit = headResultCommandOutput.Stdout.Trim();

    return string.Equals(tagCommit, headCommit, StringComparison.Ordinal)
      ? new TagPinOutcome(TagPinStatus.Match, tagCommit, headCommit, null)
      : new TagPinOutcome(TagPinStatus.Mismatch, tagCommit, headCommit, null);
  }

  private static string ShortSha(string? sha)
  {
    if (string.IsNullOrEmpty(sha))
      return "(unknown)";

    return sha.Length > 7 ? sha[..7] : sha;
  }

  private async Task<AncestorCheckOutcome> CheckHeadAncestorOfMasterAsync()
  {
    string masterRef = "origin/master";

    CommandOutput verifyResultCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", "--verify", "origin/master")
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (verifyResultCommandOutput.ExitCode != 0)
    {
      masterRef = "master";

      CommandOutput fallbackVerifyResultCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "--verify", "master")
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);

      if (fallbackVerifyResultCommandOutput.ExitCode != 0)
      {
        return new AncestorCheckOutcome(AncestorCheckStatus.MasterUnresolvable, null);
      }

      terminal.WriteLine("origin/master not found; using local master.");
    }

    CommandOutput ancestorResultCommandOutput = await Shell.Builder("git")
      .WithArguments("merge-base", "--is-ancestor", "HEAD", masterRef)
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (ancestorResultCommandOutput.ExitCode == 0)
    {
      return new AncestorCheckOutcome(AncestorCheckStatus.Ancestor, null);
    }

    if (ancestorResultCommandOutput.ExitCode == 1)
    {
      return new AncestorCheckOutcome(AncestorCheckStatus.NotAncestor, null);
    }

    return new AncestorCheckOutcome(AncestorCheckStatus.GitError, ancestorResultCommandOutput.Stderr.Trim());
  }

  internal static Task<GhRunListResult> ListRunsAsync(string sha, CancellationToken cancellationToken) =>
    Gh.Run().List()
      .WithWorkflow("workflow.yml")
      .WithCommit(sha)
      .WithStatus("success")
      .WithNoValidation()
      .ListRunsAsync(cancellationToken);

  internal static IReadOnlyList<CiRunSummary> Candidates(IReadOnlyList<GhWorkflowRun> runs, string sha) =>
    CiRunPromotion.OrderCandidateRuns([.. runs.Select(ghWorkflowRun => new CiRunSummary
    {
      DatabaseId = ghWorkflowRun.DatabaseId,
      Event = ghWorkflowRun.Event ?? "",
      HeadSha = ghWorkflowRun.HeadSha ?? "",
      CreatedAt = ghWorkflowRun.CreatedAt.UtcDateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture)
    })], sha);

  private static async Task<LocateRunOutcome> LocateCiRunAsync()
  {
    CommandOutput headResultCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", "HEAD")
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);

    if (headResultCommandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Could not determine HEAD commit: {headResultCommandOutput.Stderr.Trim()}");
    }

    string headSha = headResultCommandOutput.Stdout.Trim();

    GhRunListResult ghRunListResult;
    try
    {
      ghRunListResult = await ListRunsAsync(headSha, CancellationToken.None).ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return new LocateRunOutcome(LocateRunStatus.GhUnavailable, headSha, [], null);
    }

    if (!ghRunListResult.Success)
    {
      return new LocateRunOutcome(LocateRunStatus.GhFailed, headSha, [], ghRunListResult.Output.Stderr.Trim());
    }

    IReadOnlyList<CiRunSummary> candidateRuns = Candidates(ghRunListResult.Runs, headSha);
    return candidateRuns.Count == 0
      ? new LocateRunOutcome(LocateRunStatus.NoMatchingRun, headSha, [], null)
      : new LocateRunOutcome(LocateRunStatus.Found, headSha, candidateRuns, null);
  }

  internal async Task<DownloadArtifactOutcome> DownloadPackagesArtifactAsync(string repoRoot, IReadOnlyList<CiRunSummary> candidateRuns)
  {
    string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
    List<ExpiredArtifactEncounter> expiredEncounters = [];

    foreach (CiRunSummary ciRunSummary in candidateRuns)
    {
      CommandOutput artifactsResultCommandOutput = await Gh.Api($"repos/{{owner}}/{{repo}}/actions/runs/{ciRunSummary.DatabaseId}/artifacts")
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);

      if (artifactsResultCommandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException($"Failed to list artifacts for run {ciRunSummary.DatabaseId}: {artifactsResultCommandOutput.Stderr.Trim()}");
      }

      RunArtifactListResponse? runArtifactListResponse = JsonSerializer.Deserialize(artifactsResultCommandOutput.Stdout, DevCliJsonContext.Default.RunArtifactListResponse);
      PackagesArtifactOutcome selectPackagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact(runArtifactListResponse?.Artifacts ?? []);

      if (selectPackagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.Expired)
      {
        expiredEncounters.Add(new ExpiredArtifactEncounter(ciRunSummary.DatabaseId, ciRunSummary.Event, selectPackagesArtifactOutcome.ExpiredNames));
        continue;
      }

      if (selectPackagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.NoneMatching)
      {
        continue;
      }

      RunArtifact runArtifact = selectPackagesArtifactOutcome.RunArtifact!;

      if (Directory.Exists(artifactsDir))
      {
        Directory.Delete(artifactsDir, recursive: true);
      }

      Directory.CreateDirectory(artifactsDir);

      terminal.WriteLine($"Downloading artifact '{runArtifact.Name}' from run {ciRunSummary.DatabaseId} ({ciRunSummary.Event})...");

      int exitCode = await Gh.Run().Download(ciRunSummary.DatabaseId.ToString(System.Globalization.CultureInfo.InvariantCulture))
        .WithName(runArtifact.Name)
        .WithDirectory(artifactsDir)
        .WithWorkingDirectory(repoRoot)
        .RunAsync();

      if (exitCode != 0)
      {
        throw new InvalidOperationException($"Failed to download artifact '{runArtifact.Name}' from run {ciRunSummary.DatabaseId}!");
      }

      return new DownloadArtifactOutcome(DownloadArtifactStatus.Downloaded, ciRunSummary, runArtifact.Name, expiredEncounters);
    }

    return new DownloadArtifactOutcome(DownloadArtifactStatus.Exhausted, null, null, expiredEncounters);
  }
  internal async Task<AttestationStepResult> RunAttestationPolicyStepAsync(
    string repoRoot,
    string? cliAttestationMode,
    AttestationMode whenUnsetAttestationMode)
  {
    RepoConfig repoConfig = await repoConfigService.GetConfigAsync(CancellationToken.None).ConfigureAwait(false);
    string? rawMode = cliAttestationMode is not null
      ? cliAttestationMode
      : repoConfig.AttestationConfig?.Mode;
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode(rawMode);
    AttestationMode attestationMode = AttestationConfigResolver.EffectiveMode(attestationModeResolution, whenUnsetAttestationMode);

    if (attestationModeResolution.UnrecognizedValue is not null)
    {
      string defaultLabel = whenUnsetAttestationMode.ToString().ToLowerInvariant();
      terminal.WriteLine($"Warning: unrecognized attestation.mode '{attestationModeResolution.UnrecognizedValue}' — treating as '{defaultLabel}'. Valid values: off, warn, require.".Yellow());
    }

    if (attestationMode == AttestationMode.Off)
    {
      terminal.WriteLine("Attestation skipped (mode=off).");
      return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: null);
    }

    AttestationVerifyOutcome attestationVerifyOutcome = await AttestationVerifyRunner.VerifyAsync(repoRoot, "HEAD").ConfigureAwait(false);

    if (attestationVerifyOutcome.AttestationVerificationStatus == AttestationVerificationStatus.Valid)
    {
      terminal.WriteLine($"Attestation valid: check_set {ShortSha(attestationVerifyOutcome.CheckSet)} ts {attestationVerifyOutcome.Ts}");
      return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: null);
    }

    string message = AttestationVerifyRunner.Describe(attestationVerifyOutcome);

    if (attestationMode == AttestationMode.Require)
    {
      terminal.WriteErrorLine($"Attestation required (mode=require): {message}");
      return new AttestationStepResult(ShouldAbort: true, RepeatAdvisory: null);
    }

    string advisory = $"Attestation advisory (mode=warn, not enforced): {message}";
    terminal.WriteLine("");
    terminal.WriteLine("*******************************************************************************".Yellow());
    terminal.WriteLine($"  {advisory}".Yellow());
    terminal.WriteLine("  Set attestation.mode = \"require\" in dev.jsonc (or pass".Yellow());
    terminal.WriteLine("  --attestation require) to enforce this in CI (kanban task 458-011).".Yellow());
    terminal.WriteLine("*******************************************************************************".Yellow());

    return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: advisory);
  }

  private void AbortPipeline(string reason)
  {
    terminal.WriteLine("");
    terminal.WriteLine("===============================================================================");
    terminal.WriteLine($"  Pipeline ABORTED — {reason}");
    terminal.WriteLine("===============================================================================");
    Environment.ExitCode = 1;
  }
}
