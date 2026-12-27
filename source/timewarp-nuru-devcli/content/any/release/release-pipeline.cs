#region Purpose
// Promote tested CI packages only after tag, ancestry, attestation, version and binary gates pass.
#endregion

#region Design
// Step order: tag gate, check-version, derive packable set, locate CI run, download artifact,
// verify package set, push. Check-version names the real cause on failure: a job token without
// packages: read makes it refuse, which is not a version already released.
// Derive the packable set once so verification and push use the same package identities.
// The attestation gate honors attestation.mode and the --attestation CLI override. The unset
// default is Require, which preserves the original hard gate when the key is absent. Explicit off,
// warn and require follow the shared policy helper; typos fail closed to Require.
// propsVersion is non-null at the verify step because check-version fails the pipeline whenever it
// cannot read Version from source/Directory.Build.props.
#endregion

namespace DevCli;

internal sealed partial class ReleasePipeline(
  ITerminal terminal,
  NuGetVersionService nuGetVersionService,
  IRepoConfigService repoConfigService,
  IPackableProjectService packableProjectService,
  string feed = "https://api.nuget.org/v3/index.json",
  Func<IReadOnlyList<PackableProject>, string, Task>? notifyAsync = null)
{
  internal async Task RunAsync(string repoRoot, string? apiKey, string? cliAttestationMode)
  {
    WorkflowStageSpan.TagPipeline(System.Diagnostics.Activity.Current);

    terminal.WriteLine("Pipeline: tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push");
    terminal.WriteLine("");

    const string Mode = "release";
    string? propsVersion = null;
    string? pinnedVersion = null;
    IReadOnlyList<PackableProject> packableProjects = [];
    LocateRunOutcome? locateRunOutcome = null;

    bool tagGateOk = await WorkflowStageSpan.InStageAsync(Mode, "tag-gate", async () =>
    {
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 1/6: Release Gate — Tag Assertions");
      terminal.WriteLine("===============================================================================");

      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      propsVersion = PropsVersionReader.Read(repoRoot);

      if (eventName == "release")
      {
        string? refName = Environment.GetEnvironmentVariable("GITHUB_REF_NAME");
        TagAssertionResult tagAssertionResult = TagAssertion.Validate(refName, propsVersion);

        if (!tagAssertionResult.IsValid)
        {
          terminal.WriteErrorLine($"Release gate failed: {tagAssertionResult.Error}");
          AbortPipeline("release tag does not match source version");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        terminal.WriteLine($"Tag assertion passed: {tagAssertionResult.ExpectedTag}");
      }
      else
      {
        terminal.WriteLine("Tag assertion skipped: GITHUB_EVENT_NAME is not 'release' (break-glass/local release has no triggering ref tag to assert against; the tag-pin check below still applies).");
      }

      if (string.IsNullOrWhiteSpace(propsVersion))
      {
        terminal.WriteLine("Tag pin skipped: could not read <Version> from source/Directory.Build.props (Step 2/6 Check Version will fail with details).");
      }
      else
      {
        TagPinOutcome tagPinOutcome = await CheckTagPinAsync(propsVersion);
        string pinTag = $"v{propsVersion}";

        switch (tagPinOutcome.TagPinStatus)
        {
          case TagPinStatus.NoTag:
            terminal.WriteLine($"Tag pin: {pinTag} not yet tagged.");
            break;

          case TagPinStatus.Match:
            pinnedVersion = propsVersion;
            terminal.WriteLine($"Tag pin passed: HEAD is at {pinTag}.");
            break;

          case TagPinStatus.Mismatch:
            terminal.WriteErrorLine($"Release gate failed: tag {pinTag} already exists at commit {ShortSha(tagPinOutcome.TagCommit)}; this run is at {ShortSha(tagPinOutcome.HeadCommit)}. A partial-publish resume must run from the tag's commit (or bump the version if source changed).");
            AbortPipeline("tag pin mismatch");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case TagPinStatus.GitError:
            terminal.WriteErrorLine($"Release gate failed: tag pin check could not run — {tagPinOutcome.Detail}");
            AbortPipeline("tag pin check could not run");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          default:
            terminal.WriteErrorLine($"Release gate failed: unhandled tag pin status '{tagPinOutcome.TagPinStatus}'.");
            AbortPipeline("unhandled tag pin status");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }
      }

      AncestorCheckOutcome ancestorCheckOutcome = await CheckHeadAncestorOfMasterAsync();

      switch (ancestorCheckOutcome.AncestorCheckStatus)
      {
        case AncestorCheckStatus.NotAncestor:
          terminal.WriteErrorLine("Release gate failed: current commit is not an ancestor of master. Releases must be cut from commits on master.");
          AbortPipeline("commit not on master");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case AncestorCheckStatus.MasterUnresolvable:
          terminal.WriteErrorLine("Release gate failed: cannot resolve origin/master or master — ensure the checkout has full history (fetch-depth: 0) and a master ref exists.");
          AbortPipeline("master ref unresolvable");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case AncestorCheckStatus.GitError:
          terminal.WriteErrorLine($"Release gate failed: ancestor check could not run — {ancestorCheckOutcome.Detail}");
          AbortPipeline("ancestor check could not run");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case AncestorCheckStatus.Ancestor:
          break;

        default:
          terminal.WriteErrorLine($"Release gate failed: unhandled ancestor check status '{ancestorCheckOutcome.AncestorCheckStatus}'.");
          AbortPipeline("unhandled ancestor check status");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      AttestationStepResult attestationStepResult = await RunAttestationPolicyStepAsync(
        repoRoot,
        cliAttestationMode,
        AttestationConfigResolver.DefaultReleaseAttestationMode).ConfigureAwait(false);

      if (attestationStepResult.ShouldAbort)
      {
        AbortPipeline("attestation required (mode=require) and not valid");
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!tagGateOk)
    {
      return;
    }

    bool checkVersionOk = await WorkflowStageSpan.InStageAsync(Mode, "check-version", async () =>
    {
      terminal.WriteLine("");
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 2/6: Check Version");
      terminal.WriteLine("===============================================================================");
      RepoConfig repoConfig = await repoConfigService.GetConfigAsync(CancellationToken.None).ConfigureAwait(false);
      CheckVersionConfig? checkVersionConfig = repoConfig.CheckVersionConfig;
      CheckVersionService checkVersionService = new(nuGetVersionService, packableProjectService);
      CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(
        repoRoot, propsVersion, checkVersionConfig?.Packages, PackageFeedsResolver.Resolve(checkVersionConfig?.Feeds), CancellationToken.None).ConfigureAwait(false);

      string? abortReason = CheckVersionGate(terminal, checkVersionResult, pinnedVersion);
      if (abortReason is not null)
      {
        AbortPipeline(abortReason);
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      packableProjects = await packableProjectService
        .GetPackableProjectsAsync(repoRoot, CancellationToken.None)
        .ConfigureAwait(false);

      if (packableProjects.Count == 0)
      {
        terminal.WriteErrorLine("Release gate failed: no packable projects found under source/.");
        AbortPipeline("no packable projects found");
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      terminal.WriteLine($"Packable set ({packableProjects.Count}): {string.Join(", ", packableProjects.Select(packableProject => packableProject.PackageId))}");
      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!checkVersionOk)
    {
      return;
    }

    bool locateOk = await WorkflowStageSpan.InStageAsync(Mode, "locate-run", async () =>
    {
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 3/6: Locate CI Run");
      terminal.WriteLine("===============================================================================");

      locateRunOutcome = await LocateCiRunAsync();

      switch (locateRunOutcome.LocateRunStatus)
      {
        case LocateRunStatus.GhUnavailable:
          terminal.WriteErrorLine("Release gate failed: release mode promotes CI-built artifacts and requires the gh CLI. On runners GH_TOKEN is provided by workflow.yml; locally install gh and run 'gh auth login'.");
          AbortPipeline("gh CLI unavailable");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case LocateRunStatus.GhFailed:
          terminal.WriteErrorLine($"Release gate failed: gh run list failed — {locateRunOutcome.Detail}. If this is transient (network/rate limit), retry; for auth issues run 'gh auth login'.");
          AbortPipeline("gh run list failed");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case LocateRunStatus.NoMatchingRun:
          terminal.WriteErrorLine($"Release gate failed: no successful CI run of workflow.yml exists for commit {locateRunOutcome.HeadSha}. Only tested CI artifacts are published — this commit must pass CI first. If a run failed, fix and re-run it (gh run rerun <run-id>).");
          AbortPipeline("no successful CI run found");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

        case LocateRunStatus.Found:
          break;

        default:
          terminal.WriteErrorLine($"Release gate failed: unhandled locate-run status '{locateRunOutcome.LocateRunStatus}'.");
          AbortPipeline("unhandled locate-run status");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      terminal.WriteLine($"Found {locateRunOutcome.CandidateRuns.Count} candidate CI run(s) for commit {ShortSha(locateRunOutcome.HeadSha)}.");
      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!locateOk)
    {
      return;
    }

    bool downloadOk = await WorkflowStageSpan.InStageAsync(Mode, "download-artifact", async () =>
    {
      terminal.WriteLine("");
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 4/6: Download Artifact");
      terminal.WriteLine("===============================================================================");

      DownloadArtifactOutcome downloadArtifactOutcome = await DownloadPackagesArtifactAsync(repoRoot, locateRunOutcome!.CandidateRuns);

      if (downloadArtifactOutcome.DownloadArtifactStatus == DownloadArtifactStatus.Exhausted)
      {
        if (downloadArtifactOutcome.ExpiredEncounters.Count > 0)
        {
          string expiredDetail = string.Join("; ", downloadArtifactOutcome.ExpiredEncounters.Select(expiredArtifactEncounter => $"run {expiredArtifactEncounter.RunId} ({expiredArtifactEncounter.Event}): {string.Join(", ", expiredArtifactEncounter.ArtifactNames)}"));
          terminal.WriteErrorLine($"Release gate failed: every candidate CI run's Packages-* artifact has expired — {expiredDetail}. Re-run CI to produce a fresh tested artifact (gh run rerun {downloadArtifactOutcome.ExpiredEncounters[0].RunId}).");
        }
        else
        {
          terminal.WriteErrorLine($"Release gate failed: no candidate CI run for commit {locateRunOutcome.HeadSha} uploaded a Packages-* artifact. Re-run CI to produce one (gh run rerun {locateRunOutcome.CandidateRuns[0].DatabaseId}).");
        }

        AbortPipeline("no usable CI artifact found");
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      terminal.WriteLine($"Downloaded '{downloadArtifactOutcome.ArtifactName}' from run {downloadArtifactOutcome.CiRunSummary!.DatabaseId} ({downloadArtifactOutcome.CiRunSummary.Event}).");
      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!downloadOk)
    {
      return;
    }

    bool verifyOk = await WorkflowStageSpan.InStageAsync(Mode, "verify", async () =>
    {
      terminal.WriteLine("");
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 5/6: Verify Package Set");
      terminal.WriteLine("===============================================================================");

      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
      string[] actualNupkgPaths = Directory.Exists(artifactsDir) ? Directory.GetFiles(artifactsDir, "*.nupkg") : [];
      IReadOnlyList<string> actualFileNames = [.. actualNupkgPaths.Select(Path.GetFileName)!];

      PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actualFileNames, packableProjects, propsVersion!);

      if (!packageSetVerification.IsMatch)
      {
        if (packageSetVerification.Missing.Count > 0)
        {
          terminal.WriteErrorLine($"Release gate failed: downloaded artifact is missing package(s): {string.Join(", ", packageSetVerification.Missing)}.");
        }

        if (packageSetVerification.Unexpected.Count > 0)
        {
          terminal.WriteErrorLine($"Release gate failed: downloaded artifact has unexpected package(s): {string.Join(", ", packageSetVerification.Unexpected)}.");
        }

        terminal.WriteErrorLine($"CI run likely predates the version bump — re-run CI on commit {locateRunOutcome!.HeadSha} and retry.");
        AbortPipeline("downloaded package set does not match derived packable set");
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      IReadOnlyList<string> debugAssemblies = NupkgLayoutCheck.FindDebugAssemblies(actualNupkgPaths);
      if (debugAssemblies.Count > 0)
      {
        foreach (string failure in debugAssemblies)
        {
          terminal.WriteErrorLine($"Release gate failed: Debug or unoptimized DLL in {failure}.");
        }

        AbortPipeline("downloaded packages contain Debug or unoptimized assemblies");
        return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
      }

      terminal.WriteLine("Package set verified.");
      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!verifyOk)
    {
      return;
    }

    bool pushOk = await WorkflowStageSpan.InStageAsync(Mode, "push", async () =>
    {
      terminal.WriteLine("");
      terminal.WriteLine("===============================================================================");
      terminal.WriteLine("  Step 6/6: Push packages");
      terminal.WriteLine("===============================================================================");
      await PushAndNotifyAsync(repoRoot, packableProjects, propsVersion!, apiKey).ConfigureAwait(false);

      return WorkflowStageSpan.Result.DoneResult;
    }).ConfigureAwait(false);
    if (!pushOk)
    {
      return;
    }

    terminal.WriteLine("");
    terminal.WriteLine("===============================================================================");
    terminal.WriteLine("  Pipeline SUCCEEDED - Packages published");
    terminal.WriteLine("===============================================================================");
  }

  internal static string? CheckVersionGate(ITerminal terminal, CheckVersionResult checkVersionResult, string? pinnedVersion)
  {
    bool retrySymbols = pinnedVersion is not null && pinnedVersion == checkVersionResult.Version;
    CheckVersionReport.Write(terminal, checkVersionResult, retrySymbols);
    return checkVersionResult.CheckVersionOutcome switch
    {
      CheckVersionOutcome.NewVersion or CheckVersionOutcome.PartiallyPublished => null,
      CheckVersionOutcome.AlreadyReleased => retrySymbols ? null : "version already released",
      _ => checkVersionResult.AbortReason ?? "check-version failed"
    };
  }
}
