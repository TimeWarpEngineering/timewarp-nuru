#region Purpose
// Nuru's `dev test` runner (kanban task 614): DevCli's Jaribu runner pointed at the CI suite,
// with --phase and --coverage turned into the environment the suite reads.
#endregion
#region Design
// The one implementation of DevTestRunners.ConfigureRunner for this dev CLI. The full suite
// is tests/ci-tests/run-ci-tests.cs (it runs the standalone phase after the multi-mode
// phase unless NURU_CI_PHASE=multi), or tests/ci-standalone/run-standalone-tests.cs for
// --phase standalone. Named files run as they are, with Jaribu's tag variables only.
//
// Coverage is Jaribu's job (timewarp-jaribu 060): the runner's RunAllTests relaunches
// itself under dotnet-coverage when JARIBU_COVERAGE=1. This only sets the environment. The
// module filter replaces Jaribu's default excludes with one rule that drops every assembly
// whose file name does not start with TimeWarp.Nuru, so the multi-mode runner assembly
// (which compiles every test file) and the per-file standalone runners stay out of the line
// rate.
//
// --phase and --coverage with named files throw: both pick how the full suite runs, and
// quietly dropping them would report a run that did not happen.
#endregion

namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = NuruDevTestRunner.Create(testCommand);
}

/// <summary>Builds Nuru's <see cref="JaribuDevTestRunner"/> from <see cref="TestCommand"/>.</summary>
internal static class NuruDevTestRunner
{
  /// <summary>Directory, relative to the repository root, that receives coverage.cobertura.xml.</summary>
  internal const string CoverageResultsDirectory = "artifacts/coverage";

  /// <summary>
  /// Jaribu module-exclude regex: every assembly whose file name does not start with TimeWarp.Nuru.
  /// </summary>
  internal const string CoverageModuleFilter = @"(?i)[/\\](?!timewarp\.nuru)[^/\\]*\.(dll|exe)$";

  /// <summary>The runner for <paramref name="testCommand"/>.</summary>
  /// <exception cref="ArgumentException">An unknown phase, or --phase or --coverage with named files.</exception>
  public static IDevTestRunner Create(TestCommand testCommand)
  {
    ArgumentNullException.ThrowIfNull(testCommand);

    string phase = string.IsNullOrEmpty(testCommand.Phase) ? "all" : testCommand.Phase;
    string suiteRunfile = phase switch
    {
      "all" or "multi" => "tests/ci-tests/run-ci-tests.cs",
      "standalone" => "tests/ci-standalone/run-standalone-tests.cs",
      _ => throw new ArgumentException($"Unknown test phase: {phase}. Valid options: all, multi, standalone", nameof(testCommand))
    };

    if (testCommand.Files is { Length: > 0 })
    {
      if (!string.IsNullOrEmpty(testCommand.Phase) || testCommand.Coverage)
      {
        throw new ArgumentException("--phase and --coverage pick how the full suite runs; drop them when naming test files.", nameof(testCommand));
      }

      return new JaribuDevTestRunner(suiteRunfile);
    }

    Dictionary<string, string> environment = new(StringComparer.Ordinal) { ["NURU_CI_PHASE"] = phase };
    if (testCommand.Coverage)
    {
      string resultsDirectory = Path.Combine(Git.FindRoot() ?? Environment.CurrentDirectory, CoverageResultsDirectory);
      environment[RunfileCoverageVariables.Enable] = "1";
      environment[RunfileCoverageVariables.Results] = resultsDirectory;
      environment[RunfileCoverageVariables.ModuleFilter] = CoverageModuleFilter;
    }

    return new JaribuDevTestRunner(suiteRunfile, environment);
  }
}

/// <summary>
/// Environment variables read by Jaribu's runfile coverage mode
/// (<c>TimeWarp.Jaribu.RunfileCoverageOptions</c>; the dev CLI does not reference Jaribu).
/// </summary>
internal static class RunfileCoverageVariables
{
  internal const string Enable = "JARIBU_COVERAGE";
  internal const string Results = "JARIBU_COVERAGE_RESULTS";
  internal const string ModuleFilter = "JARIBU_COVERAGE_MODULE_FILTER";
}
