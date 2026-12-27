#region Purpose
// Resolve Git and CI evidence, preserving lookup failures separately from missing evidence.
#endregion

#region Design
// Attestation policy is shared by PR/merge and release. Precedence: CLI --attestation (is not
// null, so an empty value still overrides), then config attestation.mode, then the context default
// (DefaultPrAttestationMode or DefaultReleaseAttestationMode). Mode interpretation is pure in
// AttestationConfigResolver; the method only applies it. Off skips verify. Require verifies and
// aborts on non-Valid. Warn verifies and shows an advisory without aborting, with RepeatAdvisory
// set so PR can re-print before SUCCEEDED. Unrecognized non-blank raw values surface a typo
// warning then EffectiveMode(whenUnset), never silently Off.
// Tag pin: if tag v{version} already exists locally, HEAD must be at that tag commit. This stops a
// break-glass resume from mixing packages built from two commits under one version, since the
// release pipeline or a prior release-event run creates the tag. git rev-parse -q --verify fails
// silently on a missing tag: nonzero exit with empty stderr means NoTag, nonzero with stderr is a
// real git error.
// Ancestor check: git merge-base --is-ancestor exits 0 for ancestor, 1 for not an ancestor, and
// above 1 for a git error such as a bad ref or corrupt repo. A git error must never be reported as
// not an ancestor, which is a different verdict.
// Locate run: resolves HEAD and asks gh for every successful workflow.yml run at that commit,
// ordered by CiRunPromotion.OrderCandidateRuns (push-event preferred, then newest). gh run list
// exits 0 with an empty JSON array when nothing matches; that is NoMatchingRun, distinct from gh
// being unusable. Two unusable-gh outcomes stay distinct, matching the TagPinOutcome and
// AncestorCheckOutcome GitError precedent of surfacing the real detail. GhUnavailable means gh
// could not be launched (Amuru reports NotFound for a missing binary, while other start
// errors can throw Win32Exception). GhFailed means gh ran but exited nonzero
// (expired token, network failure, rate limit); its stderr is real diagnostics and must not hide
// behind the install gh message, which is misleading where gh is installed and authenticated via
// GH_TOKEN.
// Download artifact: walks candidate runs (already ordered push-first, newest-first) until one has
// a non-expired Packages-* artifact. A run with no matching artifact is skipped silently. A run
// whose only matches are expired is recorded so the final abort message can tell an operator that
// artifacts expired apart from CI never uploading one. On the winning run the artifacts directory
// is cleared and recreated first, because Clean no longer runs in release mode and a leftover file
// from a prior local or break-glass attempt must not survive into the verified set.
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

    return await LocateCiRunForHeadAsync(headResultCommandOutput.Stdout.Trim()).ConfigureAwait(false);
  }

  internal static async Task<LocateRunOutcome> LocateCiRunForHeadAsync(string headSha)
  {
    GhRunListResult ghRunListResult;
    try
    {
      ghRunListResult = await CiRunLookup.ListRunsAsync(headSha, CancellationToken.None).ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return new LocateRunOutcome(LocateRunStatus.GhUnavailable, headSha, [], null);
    }

    if (ghRunListResult.Output.NotFound)
    {
      return new LocateRunOutcome(LocateRunStatus.GhUnavailable, headSha, [], null);
    }

    if (!ghRunListResult.Success)
    {
      return new LocateRunOutcome(LocateRunStatus.GhFailed, headSha, [], ghRunListResult.Output.Stderr.Trim());
    }

    IReadOnlyList<CiRunSummary> candidateRuns = CiRunLookup.Candidates(ghRunListResult.Runs, headSha);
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

      RunArtifactListResponse? runArtifactListResponse = System.Text.Json.JsonSerializer.Deserialize(artifactsResultCommandOutput.Stdout, DevCliJsonContext.Default.RunArtifactListResponse);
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

      int exitCode = await Gh.Run().Download(ciRunSummary.DatabaseId)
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
    AttestationMode whenUnsetAttestationMode,
    CiMode ciMode)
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

    bool isPullRequest = ciMode == CiMode.Pr;
    string message = AttestationVerifyRunner.Describe(attestationVerifyOutcome, isPullRequest);

    if (attestationMode == AttestationMode.Require)
    {
      terminal.WriteErrorLine($"Attestation required (mode=require): {message}");
      return new AttestationStepResult(ShouldAbort: true, RepeatAdvisory: null);
    }

    string advisory = $"Attestation advisory (mode=warn, not enforced): {message}";
    terminal.WriteLine("");
    terminal.WriteLine("*******************************************************************************".Yellow());
    terminal.WriteLine($"  {advisory}".Yellow());
    if (!isPullRequest)
    {
      terminal.WriteLine("  Set attestation.mode = \"require\" in dev.jsonc (or pass".Yellow());
      terminal.WriteLine("  --attestation require) to enforce this in CI (kanban task 458-011).".Yellow());
    }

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
