#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the shared `test` route (kanban task 614): file arguments and the five selection options
// parse and reach the runner the repo registers through DevTestRunners.ConfigureRunner, a
// failing file sets a non-zero exit, and an option the runner does not support fails the run.
#endregion

#region Design
// - Guarded entirely by #if !JARIBU_MULTI: it maps TestCommand, whose endpoint file is compiled into this
//   directory's standalone runfiles (devcli/Directory.Build.props) but not into the tests/ci-tests multi-mode assembly,
//   and it implements DevTestRunners.ConfigureRunner, which a compilation can do only once. Listed in CiTestExcludes
//   and run by tests/ci-standalone/run-standalone-tests.cs.
// - Manual run: dotnet run --file tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace DevCli
{
  internal static partial class DevTestRunners
  {
    static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
      devTestRunner = TimeWarp.Nuru.Tests.DevCli.RouteDevTestRunner.CurrentRouteDevTestRunner;
  }
}

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevTestEndpointTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevTestEndpointTests>();

  public static Task Build_uses_release_and_verbose_controls_output()
  {
    BuildCommand buildCommand = new();
    string minimal = buildCommand.CreateBuild(Environment.CurrentDirectory).ToCommandString();
    minimal.ShouldContain("build --configuration Release");
    minimal.ShouldContain("--verbosity minimal");
    minimal.ShouldNotContain("clean");
    buildCommand.Verbose = true;
    buildCommand.CreateBuild(Environment.CurrentDirectory).ToCommandString().ShouldContain("--verbosity normal");
    return Task.CompletedTask;
  }

  public static async Task Dotnet_runs_release_and_forwards_only_the_requested_class()
  {
    DotNetDevTestRunner dotNetDevTestRunner = new();
    dotNetDevTestRunner.SupportedDevTestOptions.ShouldBe(DevTestOptions.FilterClass);
    DevTestContext suiteDevTestContext = new(Environment.CurrentDirectory, DevTestSelection.EmptyDevTestSelection);
    string all = DotNetDevTestRunner.CreateTest(suiteDevTestContext).ToCommandString();
    all.ShouldContain("test --configuration Release");
    all.ShouldNotContain("--filter-class");
    DevTestSelection devTestSelection = DevTestSelection.Create(null, [], [], "Example.LoginTests", null);
    DevTestContext filteredDevTestContext = new(suiteDevTestContext.RepoRoot, devTestSelection);
    DotNetDevTestRunner.CreateTest(filteredDevTestContext).ToCommandString().ShouldContain("-- --filter-class Example.LoginTests");
    (await dotNetDevTestRunner.RunFileAsync("example.cs", suiteDevTestContext, CancellationToken.None)).ShouldBe(1);
  }

  public static async Task No_arguments_runs_the_full_suite()
  {
    RouteDevTestRunner routeDevTestRunner = RouteDevTestRunner.Reset();

    (int exitCode, _) = await RunAsync(["test"]);

    exitCode.ShouldBe(0);
    routeDevTestRunner.SuiteRuns.ShouldBe(1);
    routeDevTestRunner.Files.ShouldBeEmpty();
    routeDevTestRunner.LastDevTestSelection.ShouldBe(DevTestSelection.EmptyDevTestSelection);
  }

  public static async Task Files_and_every_selection_option_reach_the_runner_in_order()
  {
    RouteDevTestRunner routeDevTestRunner = RouteDevTestRunner.Reset();
    using RouteTempFiles routeTempFiles = new("b.cs", "a.cs");

    (int exitCode, _) = await RunAsync(
    [
      "test", routeTempFiles.Paths[0], routeTempFiles.Paths[1],
      "--filter", "Name~Login",
      "--filter-tag", "ci",
      "--filter-tag", "smoke",
      "--exclude-tag", "slow",
      "--filter-class", "Suite",
      "--filter-method", "Login"
    ]);

    exitCode.ShouldBe(0);
    routeDevTestRunner.SuiteRuns.ShouldBe(0);
    routeDevTestRunner.Files.ShouldBe(routeTempFiles.Paths);
    DevTestSelection devTestSelection = routeDevTestRunner.LastDevTestSelection.ShouldNotBeNull();
    devTestSelection.Filter.ShouldBe("Name~Login");
    devTestSelection.FilterTags.ShouldBe(["ci", "smoke"]);
    devTestSelection.ExcludeTags.ShouldBe(["slow"]);
    devTestSelection.FilterClass.ShouldBe("Suite");
    devTestSelection.FilterMethod.ShouldBe("Login");
  }

  public static async Task Tag_option_takes_one_value_each_time_and_files_mix_with_options()
  {
    RouteDevTestRunner routeDevTestRunner = RouteDevTestRunner.Reset();
    using RouteTempFiles routeTempFiles = new("a.cs", "b.cs");

    (int exitCode, _) = await RunAsync(
      ["test", "--filter-tag", "ci", routeTempFiles.Paths[0], "--filter-tag", "smoke", routeTempFiles.Paths[1]]);

    exitCode.ShouldBe(0);
    routeDevTestRunner.Files.ShouldBe(routeTempFiles.Paths);
    routeDevTestRunner.LastDevTestSelection.ShouldNotBeNull().FilterTags.ShouldBe(["ci", "smoke"]);
  }

  public static async Task Failing_file_sets_a_non_zero_exit_code()
  {
    RouteDevTestRunner routeDevTestRunner = RouteDevTestRunner.Reset();
    using RouteTempFiles routeTempFiles = new("pass.cs", "fail.cs");
    routeDevTestRunner.FailingFile = routeTempFiles.Paths[1];

    (int exitCode, string output) = await RunAsync(["test", routeTempFiles.Paths[0], routeTempFiles.Paths[1]]);

    exitCode.ShouldBe(1);
    output.ShouldContain($"PASS {routeTempFiles.Paths[0]}");
    output.ShouldContain($"FAIL {routeTempFiles.Paths[1]}");
  }

  public static async Task Unsupported_option_fails_the_run()
  {
    RouteDevTestRunner routeDevTestRunner = RouteDevTestRunner.Reset();
    routeDevTestRunner.SupportedDevTestOptions = DevTestOptions.FilterTag;

    (int exitCode, string output) = await RunAsync(["test", "--filter-class", "Suite"]);

    exitCode.ShouldBe(1);
    routeDevTestRunner.SuiteRuns.ShouldBe(0);
    output.ShouldContain("does not support --filter-class");
  }

  public static async Task Help_lists_the_selection_options()
  {
    RouteDevTestRunner.Reset();

    (_, string output) = await RunAsync(["test", "--help"]);

    output.ShouldContain("--filter-tag");
    output.ShouldContain("--exclude-tag");
    output.ShouldContain("--filter-class");
    output.ShouldContain("--filter-method");
  }

  private static async Task<(int ExitCode, string Output)> RunAsync(string[] args)
  {
    int originalExitCode = Environment.ExitCode;
    try
    {
      Environment.ExitCode = 0;
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<TestCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(args);
      return (exitCode != 0 ? exitCode : Environment.ExitCode, testTerminal.Output + testTerminal.ErrorOutput);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }
}

internal sealed class RouteDevTestRunner : IDevTestRunner
{
  public static RouteDevTestRunner CurrentRouteDevTestRunner { get; private set; } = new();

  public static RouteDevTestRunner Reset() => CurrentRouteDevTestRunner = new RouteDevTestRunner();

  public List<string> Files { get; } = [];

  public int SuiteRuns { get; private set; }

  public string? FailingFile { get; set; }

  public DevTestSelection? LastDevTestSelection { get; private set; }

  public string Name => "route";

  public DevTestOptions SupportedDevTestOptions { get; set; } = DevTestOptions.All;

  public ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    LastDevTestSelection = devTestContext.DevTestSelection;
    SuiteRuns++;
    return ValueTask.FromResult(0);
  }

  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    LastDevTestSelection = devTestContext.DevTestSelection;
    Files.Add(filePath);
    return ValueTask.FromResult(filePath == FailingFile ? 1 : 0);
  }
}

internal sealed class RouteTempFiles : IDisposable
{
  private readonly string Root;

  public RouteTempFiles(params string[] names)
  {
    Root = Path.Combine(Path.GetTempPath(), $"dev-test-route-{Guid.NewGuid():N}");
    Directory.CreateDirectory(Root);
    Paths = [.. names.Select(name => Path.Combine(Root, name))];
    foreach (string path in Paths)
    {
      File.WriteAllText(path, string.Empty);
    }
  }

  public string[] Paths { get; }

  public void Dispose() => Directory.Delete(Root, recursive: true);
}

}
#endif
