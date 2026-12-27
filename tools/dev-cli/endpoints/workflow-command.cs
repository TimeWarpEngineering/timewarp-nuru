#region Purpose
// Orchestrates the full CI/CD pipeline for dev workflow, detecting the mode from GITHUB_EVENT_NAME or an
// explicit --mode flag.
#endregion

#region Design
// PR/merge prints ProcessorCount and a duration after each step so a hosted
// log can be compared phase by phase without scraping timestamps.
// The same boundaries are child spans (WorkflowStageSpan) parented to the
// workflow command span. The terminal lines stay; the trace is a second copy.
// --stage runs one slice of the PR/merge pipeline. workflow.yml runs
// build, samples, test-multi and test-standalone as parallel jobs, and its
// final `ci` job uploads the build job's packages once every job passed.
// The package integrity gate needs build and tests on one machine, so only
// the full pipeline (stage all, the local default) runs it. In CI the
// separate runners give the same guarantee.
// Pull request build decision: PullRequestBuildClassifier from
// TimeWarp.Nuru.DevCli content decides whether a pull request needs build and
// test. Check Markdown links before publishing either skip decision so even
// documentation-only pull requests get checked. --stage classify writes code=true|false to
// GITHUB_OUTPUT; workflow.yml's changes job runs it, and the stage jobs skip on
// code=false. --stage all (the local default) asks the same question first and
// stops before attestation when the answer is skip. The single stages never
// re-ask: the changes job already did. Repo additions to the rule live in
// dev.jsonc (.tools/timewarp/dev-cli/dev.jsonc, else the pilot .tools/devcli/dev.jsonc,
// else the legacy .timewarp/dev.jsonc) under pullRequestBuild.
// Green-key ledger: --stage green-key logs hit or
// miss and writes green_key_run. The workflow skips stages on skip, runs only
// the build stage on pack-only, and runs every stage on full. --stage
// green-key-skip attests and, on a master skip, downloads the carried
// Packages-* into artifacts/packages. --stage green-key-finish logs the end
// line and stages a marker after a full success only. A skip does not retest,
// so it does not stage a marker. classify and all observe too.
// Partial files: .verification and .green-key. DevCli owns ReleasePipeline.
// Modes: pr and merge run the pull request build decision, attestation, clean, build, verify-samples
// and test (--stage runs one slice, --stage classify checks links and decides whether to build). The samples stage also
// compiles shipped DevCli sources with consumer analyzers outside Nuru's .editorconfig, so local
// and hosted runs catch diagnostics that the repository hides. Release runs tag-gate,
// check-version, locate-run, download-artifact, verify and push with no rebuild: it promotes
// the exact nupkg set that master-merge CI already built, tested and uploaded for this commit.
// Event mapping: pull_request is pr, push is merge, release is release, workflow_dispatch is
// merge. A manual dispatch never publishes by default; a break-glass release requires an explicit
// --mode release, wired in workflow.yml behind a confirm input.
// The --stage check runs before the release check, because a release event may log the green key
// and must not be told that --stage applies to PR/merge mode only.
// When --stage classify finds code=false, the ci job does not run, so the end line is logged in
// that stage.
// Package integrity gate: part 1 snapshots the hash of every nupkg after the build step. Part 2
// runs after the pipeline and requires the uploaded artifact to be byte-identical to the Release
// packages verified in the build step, proving the samples and test steps did not rebuild or
// repack them. Only the full pipeline runs build, samples and tests on one machine. Split CI
// builds and uploads packages in the build job, and the samples and test jobs run on other runners
// that cannot touch them.
// Test legs on GitHub Actions collect coverage; the workflow installs dotnet-coverage and uploads
// artifacts/coverage. The shared test command sets the exit code instead of throwing.
// The attestation advisory (warn mode only) is repeated immediately before the SUCCEEDED banner so
// it is not lost above scrollback from the clean, build, verify-samples and test output.
#endregion

namespace DevCli;

[NuruRoute("workflow", Description = "Run full CI/CD pipeline")]
public sealed partial class WorkflowCommand : ICommand<Unit>
{
  [Option("mode", "m", Description = "CI mode: pr, merge, or release (auto-detected from GITHUB_EVENT_NAME if not specified)")]
  public string? Mode { get; set; }

  [Option("stage", "s", Description = "PR/merge stage: all (default), classify, build, samples, test-multi, test-standalone, green-key, green-key-skip, or green-key-finish")]
  public string? Stage { get; set; }

  [Option("api-key", Description = "NuGet API key for publishing (from OIDC Trusted Publishing)")]
  public string? ApiKey { get; set; }

  [Option("attestation", Description = "Attestation mode override for this run: off, warn, or require (overrides dev.jsonc attestation.mode)")]
  public string? Attestation { get; set; }

  internal sealed partial class Handler : IRequestHandler<WorkflowCommand, Unit>
  {
    private const string StageAll = "all";
    private const string StageClassify = "classify";
    private const string StageBuild = "build";
    private const string StageSamples = "samples";
    private const string StageTestMulti = "test-multi";
    private const string StageTestStandalone = "test-standalone";
    private const string StageGreenKey = "green-key";
    private const string StageGreenKeySkip = "green-key-skip";
    private const string StageGreenKeyFinish = "green-key-finish";

    private readonly ITerminal Terminal;
    private readonly IRepoCleanService RepoCleanService;
    private readonly ReleasePipeline ReleasePipeline;
    private readonly IPackableProjectService PackableProjectService;

    private static string RepositoryRoot => Git.FindRoot()
      ?? throw new InvalidOperationException("Could not find git repository root (.git not found)");

    public Handler
    (
      ITerminal terminal,
      IRepoCleanService repoCleanService,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService
    )
    {
      Terminal = terminal;
      RepoCleanService = repoCleanService;
      ReleasePipeline = new ReleasePipeline(terminal, nuGetVersionService, repoConfigService, packableProjectService);
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(WorkflowCommand command, CancellationToken ct)
    {
      CiMode ciMode = DetermineMode(command.Mode);

      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine($"  CI/CD Pipeline - Mode: {ciMode}");
      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine("");

      string stage = string.IsNullOrEmpty(command.Stage) ? StageAll : command.Stage;
      if (stage is not (
        StageAll or StageClassify or StageBuild or StageSamples or StageTestMulti or StageTestStandalone
        or StageGreenKey or StageGreenKeySkip or StageGreenKeyFinish))
      {
        throw new ArgumentException(
          $"Unknown stage: {stage}. Valid options: all, classify, build, samples, test-multi, test-standalone, green-key, green-key-skip, green-key-finish");
      }

      if (stage == StageGreenKey)
      {
        await GreenKeyLedger.ObserveAsync(Terminal, NuruGreenKey.GreenKeyPaths, ciMode == CiMode.Release, ct).ConfigureAwait(false);
        return Unit.Value;
      }

      if (stage == StageGreenKeySkip)
      {
        await RunGreenKeySkipAsync(ciMode).ConfigureAwait(false);
        return Unit.Value;
      }

      if (stage == StageGreenKeyFinish)
      {
        GreenKeyLedger.FinishFromEnvironment(Terminal);
        return Unit.Value;
      }

      if (ciMode == CiMode.Release)
      {
        if (stage != StageAll)
        {
          throw new ArgumentException("--stage applies to PR/merge mode only; release mode builds nothing.");
        }

        await ReleasePipeline.RunAsync(RepositoryRoot, command.ApiKey, command.Attestation);
      }
      else
      {
        GreenKeyObservation? greenKeyObservation = null;
        string? greenPipeline = null;
        try
        {
          if (stage is StageAll or StageClassify)
          {
            await MarkdownLinks.VerifyAsync(RepositoryRoot, ct);
            PullRequestBuildDecision pullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(RepositoryRoot, ct);
            Terminal.WriteLine(pullRequestBuildDecision.Message);
            greenKeyObservation = await GreenKeyLedger.ObserveAsync(Terminal, NuruGreenKey.GreenKeyPaths, releaseMode: false, ct).ConfigureAwait(false);
            await WriteGitHubOutputAsync("code", pullRequestBuildDecision.RequiresBuild ? "true" : "false", ct);
            if (!pullRequestBuildDecision.RequiresBuild)
            {
              greenPipeline = GreenKeyLog.PathSkipped;
              return Unit.Value;
            }

            if (stage == StageClassify)
            {
              return Unit.Value;
            }
          }

          await RunPrWorkflowAsync(command.Attestation, stage, ciMode);
          if (greenKeyObservation is not null)
          {
            greenPipeline = Environment.ExitCode == 0 ? GreenKeyLog.Succeeded : GreenKeyLog.Failed;
          }
        }
        catch (Exception)
        {
          if (greenKeyObservation is not null)
          {
            greenPipeline = GreenKeyLog.Failed;
          }

          throw;
        }
        finally
        {
          if (greenKeyObservation is not null && greenPipeline is not null)
          {
            try
            {
              GreenKeyLedger.Finish(Terminal, greenKeyObservation, greenPipeline);
            }
            catch (Exception exception)
            {
              Terminal.WriteErrorLine(
                "green-key-v1 marker-write=failed error=" + GreenKeyLog.Redact(exception.Message));
            }
          }
        }
      }

      return Unit.Value;
    }

    private static async Task WriteGitHubOutputAsync(string name, string value, CancellationToken cancellationToken)
    {
      string? outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
      if (string.IsNullOrEmpty(outputPath))
      {
        return;
      }

      await File.AppendAllTextAsync(outputPath, $"{name}={value}\n", cancellationToken);
    }

    private void WriteStepDuration(Stopwatch stepStopwatch, string label)
    {
      Terminal.WriteLine($"{label} finished in {FormatSeconds(stepStopwatch.Elapsed)}");
      stepStopwatch.Restart();
    }

    private static string FormatSeconds(TimeSpan elapsed)
      => elapsed.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s";

    private CiMode DetermineMode(string? explicitMode)
    {
      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      CiMode ciMode = CiModeDetector.DetermineMode(explicitMode, eventName);

      if (string.IsNullOrEmpty(explicitMode))
      {
        string displayEventName = eventName ?? "(not set)";
        Terminal.WriteLine($"Detected GITHUB_EVENT_NAME: {displayEventName} -> Mode: {ciMode}");
      }

      return ciMode;
    }

    private static string ModeName(CiMode ciMode) => ciMode switch
    {
      CiMode.Pr => "pr",
      CiMode.Merge => "merge",
      CiMode.Release => "release",
      _ => throw new ArgumentOutOfRangeException(nameof(ciMode), ciMode, "Unknown CI mode.")
    };

    private async Task RunPrWorkflowAsync(string? cliAttestationMode, string stage, CiMode ciMode)
    {
      string mode = ModeName(ciMode);
      WorkflowStageSpan.TagPipeline(Activity.Current);

      bool all = stage == StageAll;
      bool runBuild = all || stage == StageBuild;
      bool runSamples = all || stage == StageSamples;
      string? testPhase = stage switch
      {
        StageAll => "all",
        StageTestMulti => "multi",
        StageTestStandalone => "standalone",
        _ => null
      };

      List<string> stepNames = [];
      if (runBuild)
      {
        stepNames.AddRange(["Attestation", "Clean", "Build"]);
      }

      if (runSamples)
      {
        stepNames.Add("Verify Samples");
      }

      if (testPhase is not null)
      {
        stepNames.Add(all ? "Test" : $"Test ({testPhase})");
      }

      Terminal.WriteLine($"Pipeline: {string.Join(" -> ", stepNames.Select(static name => name.ToLowerInvariant()))}");
      if (!all)
      {
        Terminal.WriteLine($"Stage: {stage} (the other stages run as parallel CI jobs)");
      }

      Terminal.WriteLine($"ProcessorCount: {Environment.ProcessorCount}");
      Terminal.WriteLine("");

      string repoRoot = RepositoryRoot;
      Stopwatch pipelineStopwatch = Stopwatch.StartNew();
      Stopwatch stepStopwatch = Stopwatch.StartNew();
      int stepNumber = 0;
      ReleasePipeline.AttestationStepResult? attestationStepResult = null;
      Dictionary<string, string>? packageHashes = null;
      string packagesDir = Path.Combine(repoRoot, "artifacts", "packages");

      if (runBuild)
      {
        bool attestationOk = await WorkflowStageSpan.InStageAsync(mode, "attestation", async () =>
        {
          string label = BeginStep(++stepNumber, stepNames);
          attestationStepResult = await ReleasePipeline.RunAttestationPolicyStepAsync(
            repoRoot,
            cliAttestationMode,
            AttestationConfigResolver.DefaultPrAttestationMode, ciMode).ConfigureAwait(false);
          WriteStepDuration(stepStopwatch, label);

          if (attestationStepResult.ShouldAbort)
          {
            AbortPipeline("attestation required (mode=require) and not valid");
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort);
          }

          return WorkflowStageSpan.Result.DoneResult;
        }).ConfigureAwait(false);
        if (!attestationOk)
        {
          return;
        }

        await WorkflowStageSpan.InStageAsync(mode, "clean", async () =>
        {
          string label = BeginStep(++stepNumber, stepNames);
          CleanCommand.Handler cleanHandler = new(Terminal, RepoCleanService);
          await cleanHandler.Handle(new CleanCommand(), CancellationToken.None);
          WriteStepDuration(stepStopwatch, label);
          return WorkflowStageSpan.Result.DoneResult;
        }).ConfigureAwait(false);

        bool buildOk = await WorkflowStageSpan.InStageAsync(mode, "build", async () =>
        {
          string label = BeginStep(++stepNumber, stepNames);
          BuildCommand.Handler buildHandler = new(Terminal, PackableProjectService);
          await buildHandler.Handle(new BuildCommand(), CancellationToken.None);

          if (!VerifyBuiltPackages(repoRoot))
          {
            return WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PackageLayoutGate);
          }

          packageHashes = HashPackages(packagesDir);
          WriteStepDuration(stepStopwatch, label);
          return WorkflowStageSpan.Result.DoneResult;
        }).ConfigureAwait(false);
        if (!buildOk)
        {
          return;
        }
      }

      if (runSamples)
      {
        await WorkflowStageSpan.InStageAsync(mode, "verify-samples", async () =>
        {
          string label = BeginStep(++stepNumber, stepNames);
          VerifySamplesCommand.Handler verifySamplesHandler = new(Terminal);
          await verifySamplesHandler.Handle(new VerifySamplesCommand(), CancellationToken.None);

          Terminal.WriteLine("DevCli consumer check");
          CommandResult consumerBuildCommandResult = DotNet.Build()
            .WithProject(Path.Combine(repoRoot, "tests", "devcli-consumer-check", "devcli-consumer-check.csproj"))
            .Build();
          if (await consumerBuildCommandResult.RunAsync() != 0)
          {
            throw new InvalidOperationException("DevCli consumer check failed");
          }

          WriteStepDuration(stepStopwatch, label);
          return WorkflowStageSpan.Result.DoneResult;
        }).ConfigureAwait(false);
      }

      if (testPhase is not null)
      {
        await WorkflowStageSpan.InStageAsync(mode, "test", async () =>
        {
          string label = BeginStep(++stepNumber, stepNames);
          TestCommand.Handler testHandler = new(Terminal);
          bool coverage = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
          await testHandler.Handle(new TestCommand { Phase = testPhase, Coverage = coverage }, CancellationToken.None);
          if (Environment.ExitCode != 0)
          {
            throw new InvalidOperationException($"Tests failed with exit code {Environment.ExitCode}");
          }

          WriteStepDuration(stepStopwatch, label);
          return WorkflowStageSpan.Result.DoneResult;
        }).ConfigureAwait(false);
      }

      if (all && packageHashes is not null)
      {
        if (!VerifyPackagesUnchanged(packagesDir, packageHashes))
        {
          return;
        }
      }

      pipelineStopwatch.Stop();
      Terminal.WriteLine($"Pipeline finished in {FormatSeconds(pipelineStopwatch.Elapsed)}");

      if (attestationStepResult?.RepeatAdvisory is not null)
      {
        Terminal.WriteLine("");
        Terminal.WriteLine(attestationStepResult.RepeatAdvisory.Yellow());
      }

      Terminal.WriteLine("");
      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine("  Pipeline SUCCEEDED");
      Terminal.WriteLine("===============================================================================");
    }
  }
}
