#region Purpose
// Workflow handler: the release-mode pipeline (tag gate through NuGet push).
#endregion

#region Design
// Step order: tag gate, check-version, derive packable set, locate CI run, download artifact,
// verify package set, push. Check-version names the real cause on failure: a job token without
// packages: read makes it refuse, which is not a version already released.
// The packable set is derived once, right after check-version and before Clean and Build. An empty
// set must abort before those steps waste time. The same list goes to both Pack and Push and is
// printed so release logs show exactly what will ship.
// The attestation gate honors attestation.mode and the --attestation CLI override. The unset
// default is Require, which preserves the original hard gate when the key is absent. Explicit off,
// warn and require follow the shared policy helper; typos fail closed to Require.
// propsVersion is non-null at the verify step because check-version fails the pipeline whenever it
// cannot read Version from source/Directory.Build.props.
#endregion

namespace DevCli;

public sealed partial class WorkflowCommand
{
  internal sealed partial class Handler
  {
    private async Task RunReleaseWorkflowAsync(string? apiKey, string? cliAttestationMode, string mode)
    {
      WorkflowStageSpan.TagPipeline(Activity.Current);

      Terminal.WriteLine("Pipeline: tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push");
      Terminal.WriteLine("");

      string repoRoot = ResolveRepoRoot();
      string? propsVersion = null;
      IReadOnlyList<PackableProject> packableProjects = [];
      LocateRunOutcome? locateRunOutcome = null;

      bool tagGateOk = await InStageAsync(mode, "tag-gate", async () =>
      {
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 1/6: Release Gate — Tag Assertions");
        Terminal.WriteLine("===============================================================================");

        string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
        propsVersion = ReadPropsVersion(repoRoot);

        if (eventName == "release")
        {
          string? refName = Environment.GetEnvironmentVariable("GITHUB_REF_NAME");
          TagAssertionResult tagAssertionResult = TagAssertion.Validate(refName, propsVersion);

          if (!tagAssertionResult.IsValid)
          {
            Terminal.WriteErrorLine($"Release gate failed: {tagAssertionResult.Error}");
            AbortPipeline("release tag does not match source version");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
          }

          Terminal.WriteLine($"Tag assertion passed: {tagAssertionResult.ExpectedTag}");
        }
        else
        {
          Terminal.WriteLine("Tag assertion skipped: GITHUB_EVENT_NAME is not 'release' (break-glass/local release has no triggering ref tag to assert against; the tag-pin check below still applies).");
        }

        if (string.IsNullOrWhiteSpace(propsVersion))
        {
          Terminal.WriteLine("Tag pin skipped: could not read <Version> from source/Directory.Build.props (Step 2/6 Check Version will fail with details).");
        }
        else
        {
          TagPinOutcome tagPinOutcome = await CheckTagPinAsync(propsVersion);
          string pinTag = $"v{propsVersion}";

          switch (tagPinOutcome.TagPinStatus)
          {
            case TagPinStatus.NoTag:
              Terminal.WriteLine($"Tag pin: {pinTag} not yet tagged.");
              break;

            case TagPinStatus.Match:
              Terminal.WriteLine($"Tag pin passed: HEAD is at {pinTag}.");
              break;

            case TagPinStatus.Mismatch:
              Terminal.WriteErrorLine($"Release gate failed: tag {pinTag} already exists at commit {ShortSha(tagPinOutcome.TagCommit)}; this run is at {ShortSha(tagPinOutcome.HeadCommit)}. A partial-publish resume must run from the tag's commit (or bump the version if source changed).");
              AbortPipeline("tag pin mismatch");
              return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

            case TagPinStatus.GitError:
              Terminal.WriteErrorLine($"Release gate failed: tag pin check could not run — {tagPinOutcome.Detail}");
              AbortPipeline("tag pin check could not run");
              return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

            default:
              Terminal.WriteErrorLine($"Release gate failed: unhandled tag pin status '{tagPinOutcome.TagPinStatus}'.");
              AbortPipeline("unhandled tag pin status");
              return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
          }
        }

        AncestorCheckOutcome ancestorCheckOutcome = await CheckHeadAncestorOfMasterAsync();

        switch (ancestorCheckOutcome.AncestorCheckStatus)
        {
          case AncestorCheckStatus.NotAncestor:
            Terminal.WriteErrorLine("Release gate failed: current commit is not an ancestor of master. Releases must be cut from commits on master.");
            AbortPipeline("commit not on master");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case AncestorCheckStatus.MasterUnresolvable:
            Terminal.WriteErrorLine("Release gate failed: cannot resolve origin/master or master — ensure the checkout has full history (fetch-depth: 0) and a master ref exists.");
            AbortPipeline("master ref unresolvable");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case AncestorCheckStatus.GitError:
            Terminal.WriteErrorLine($"Release gate failed: ancestor check could not run — {ancestorCheckOutcome.Detail}");
            AbortPipeline("ancestor check could not run");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case AncestorCheckStatus.Ancestor:
            break;

          default:
            Terminal.WriteErrorLine($"Release gate failed: unhandled ancestor check status '{ancestorCheckOutcome.AncestorCheckStatus}'.");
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

      bool checkVersionOk = await InStageAsync(mode, "check-version", async () =>
      {
        Terminal.WriteLine("");
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 2/6: Check Version");
        Terminal.WriteLine("===============================================================================");
        CheckVersionCommand.Handler checkVersionHandler = new(Terminal, NuGetVersionService, ConfigServiceRepoConfigService, PackableProjectService);
        await checkVersionHandler.Handle(new CheckVersionCommand(), CancellationToken.None);

        if (Environment.ExitCode != 0)
        {
          AbortPipeline(CheckVersionAbort.FormatAbortReason(checkVersionHandler.LastCheckVersionOutcome, checkVersionHandler.GitHubPackageFeedUnreadableException));
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        packableProjects = await PackableProjectService
          .GetPackableProjectsAsync(repoRoot, CancellationToken.None)
          .ConfigureAwait(false);

        if (packableProjects.Count == 0)
        {
          Terminal.WriteErrorLine("Release gate failed: no packable projects found under source/.");
          AbortPipeline("no packable projects found");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        Terminal.WriteLine($"Packable set ({packableProjects.Count}): {string.Join(", ", packableProjects.Select(packableProject => packableProject.PackageId))}");
        return WorkflowStageSpan.Result.DoneResult;
      }).ConfigureAwait(false);
      if (!checkVersionOk)
      {
        return;
      }

      bool locateOk = await InStageAsync(mode, "locate-run", async () =>
      {
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 3/6: Locate CI Run");
        Terminal.WriteLine("===============================================================================");

        locateRunOutcome = await LocateCiRunAsync();

        switch (locateRunOutcome.LocateRunStatus)
        {
          case LocateRunStatus.GhUnavailable:
            Terminal.WriteErrorLine("Release gate failed: release mode promotes CI-built artifacts and requires the gh CLI. On runners GH_TOKEN is provided by workflow.yml; locally install gh and run 'gh auth login'.");
            AbortPipeline("gh CLI unavailable");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case LocateRunStatus.GhFailed:
            Terminal.WriteErrorLine($"Release gate failed: gh run list failed — {locateRunOutcome.Detail}. If this is transient (network/rate limit), retry; for auth issues run 'gh auth login'.");
            AbortPipeline("gh run list failed");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case LocateRunStatus.NoMatchingRun:
            Terminal.WriteErrorLine($"Release gate failed: no successful CI run of workflow.yml exists for commit {locateRunOutcome.HeadSha}. Only tested CI artifacts are published — this commit must pass CI first. If a run failed, fix and re-run it (gh run rerun <run-id>).");
            AbortPipeline("no successful CI run found");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);

          case LocateRunStatus.Found:
            break;

          default:
            Terminal.WriteErrorLine($"Release gate failed: unhandled locate-run status '{locateRunOutcome.LocateRunStatus}'.");
            AbortPipeline("unhandled locate-run status");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        Terminal.WriteLine($"Found {locateRunOutcome.CandidateRuns.Count} candidate CI run(s) for commit {ShortSha(locateRunOutcome.HeadSha)}.");
        return WorkflowStageSpan.Result.DoneResult;
      }).ConfigureAwait(false);
      if (!locateOk)
      {
        return;
      }

      bool downloadOk = await InStageAsync(mode, "download-artifact", async () =>
      {
        Terminal.WriteLine("");
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 4/6: Download Artifact");
        Terminal.WriteLine("===============================================================================");

        DownloadArtifactOutcome downloadArtifactOutcome = await DownloadPackagesArtifactAsync(repoRoot, locateRunOutcome!.CandidateRuns);

        if (downloadArtifactOutcome.DownloadArtifactStatus == DownloadArtifactStatus.Exhausted)
        {
          if (downloadArtifactOutcome.ExpiredEncounters.Count > 0)
          {
            string expiredDetail = string.Join("; ", downloadArtifactOutcome.ExpiredEncounters.Select(expiredArtifactEncounter => $"run {expiredArtifactEncounter.RunId} ({expiredArtifactEncounter.Event}): {string.Join(", ", expiredArtifactEncounter.ArtifactNames)}"));
            Terminal.WriteErrorLine($"Release gate failed: every candidate CI run's Packages-* artifact has expired — {expiredDetail}. Re-run CI to produce a fresh tested artifact (gh run rerun {downloadArtifactOutcome.ExpiredEncounters[0].RunId}).");
          }
          else
          {
            Terminal.WriteErrorLine($"Release gate failed: no candidate CI run for commit {locateRunOutcome.HeadSha} uploaded a Packages-* artifact. Re-run CI to produce one (gh run rerun {locateRunOutcome.CandidateRuns[0].DatabaseId}).");
          }

          AbortPipeline("no usable CI artifact found");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        Terminal.WriteLine($"Downloaded '{downloadArtifactOutcome.ArtifactName}' from run {downloadArtifactOutcome.CiRunSummary!.DatabaseId} ({downloadArtifactOutcome.CiRunSummary.Event}).");
        return WorkflowStageSpan.Result.DoneResult;
      }).ConfigureAwait(false);
      if (!downloadOk)
      {
        return;
      }

      bool verifyOk = await InStageAsync(mode, "verify", async () =>
      {
        Terminal.WriteLine("");
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 5/6: Verify Package Set");
        Terminal.WriteLine("===============================================================================");

        string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
        string[] actualNupkgPaths = Directory.Exists(artifactsDir) ? Directory.GetFiles(artifactsDir, "*.nupkg") : [];
        IReadOnlyList<string> actualFileNames = [.. actualNupkgPaths.Select(Path.GetFileName)!];

        PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actualFileNames, packableProjects, propsVersion!);

        if (!packageSetVerification.IsMatch)
        {
          if (packageSetVerification.Missing.Count > 0)
          {
            Terminal.WriteErrorLine($"Release gate failed: downloaded artifact is missing package(s): {string.Join(", ", packageSetVerification.Missing)}.");
          }

          if (packageSetVerification.Unexpected.Count > 0)
          {
            Terminal.WriteErrorLine($"Release gate failed: downloaded artifact has unexpected package(s): {string.Join(", ", packageSetVerification.Unexpected)}.");
          }

          Terminal.WriteErrorLine($"CI run likely predates the version bump — re-run CI on commit {locateRunOutcome!.HeadSha} and retry.");
          AbortPipeline("downloaded package set does not match derived packable set");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        IReadOnlyList<string> debugAssemblies = NupkgLayoutCheck.FindDebugAssemblies(actualNupkgPaths);
        if (debugAssemblies.Count > 0)
        {
          foreach (string failure in debugAssemblies)
          {
            Terminal.WriteErrorLine($"Release gate failed: Debug or unoptimized DLL in {failure}.");
          }

          AbortPipeline("downloaded packages contain Debug or unoptimized assemblies");
          return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
        }

        Terminal.WriteLine("Package set verified.");
        return WorkflowStageSpan.Result.DoneResult;
      }).ConfigureAwait(false);
      if (!verifyOk)
      {
        return;
      }

      bool pushOk = await InStageAsync(mode, "push", async () =>
      {
        Terminal.WriteLine("");
        Terminal.WriteLine("===============================================================================");
        Terminal.WriteLine("  Step 6/6: Push to NuGet");
        Terminal.WriteLine("===============================================================================");
        await PushPackagesAsync(repoRoot, packableProjects, apiKey);
        return WorkflowStageSpan.Result.DoneResult;
      }).ConfigureAwait(false);
      if (!pushOk)
      {
        return;
      }

      Terminal.WriteLine("");
      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine("  Pipeline SUCCEEDED - Packages published to NuGet.org");
      Terminal.WriteLine("===============================================================================");
    }
  }
}
