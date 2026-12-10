#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests per-route help support (Task #356).
// Validates "command --help" shows command-specific help instead of full app help.
// Covers: simple commands, grouped commands, options display, parameter sections.
#endregion

#region Design
// Endpoint DSL [Parameter(Description)] must render in per-route help. The Description column is omitted when
// no parameter has one.
// deploy --help lists every route whose leading literal is "deploy", most specific first, in the same
// per-route layout.
// Handler flags live in a static class to avoid lambda closures.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class PerRouteHelpTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PerRouteHelpTests>();

  public static async Task Should_show_route_specific_help_for_simple_command()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}").WithHandler((string env) => "Deployed to " + env).WithDescription("Deploy to an environment").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("deploy").ShouldBeTrue();
    testTerminal.OutputContains("env").ShouldBeTrue();
    testTerminal.OutputContains("Deploy to an environment").ShouldBeTrue();
  }

  public static async Task Should_show_route_specific_help_with_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build {project}").WithHandler((string project) => "Built " + project).WithDescription("Build a project").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-h"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("build").ShouldBeTrue();
    testTerminal.OutputContains("project").ShouldBeTrue();
    testTerminal.OutputContains("Build a project").ShouldBeTrue();
  }

  public static async Task Should_show_full_app_help_for_standalone_help_flag()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("myapp")
      .Map("deploy {env}").WithHandler((string env) => "Deployed").WithDescription("Deploy command").Done()
      .Map("build {project}").WithHandler((string project) => "Built").WithDescription("Build command").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("myapp").ShouldBeTrue();
    testTerminal.OutputContains("deploy").ShouldBeTrue();
    testTerminal.OutputContains("build").ShouldBeTrue();
  }

  public static async Task Should_show_grouped_command_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "Set " + key + "=" + value).WithDescription("Set a config value").Done()
        .Map("get {key}").WithHandler((string key) => "Got " + key).WithDescription("Get a config value").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["config", "set", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("config").ShouldBeTrue();
    testTerminal.OutputContains("set").ShouldBeTrue();
    testTerminal.OutputContains("key").ShouldBeTrue();
    testTerminal.OutputContains("value").ShouldBeTrue();
    testTerminal.OutputContains("Set a config value").ShouldBeTrue();
  }

  public static async Task Should_show_options_in_route_specific_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --force,-f? --dry-run,-d?").WithHandler((string env, bool force, bool dryRun) => "done").WithDescription("Deploy with options").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("deploy").ShouldBeTrue();
    testTerminal.OutputContains("env").ShouldBeTrue();
    testTerminal.OutputContains("--force").ShouldBeTrue();
    testTerminal.OutputContains("-f").ShouldBeTrue();
    testTerminal.OutputContains("--dry-run").ShouldBeTrue();
    testTerminal.OutputContains("-d").ShouldBeTrue();
  }

  public static async Task Should_show_parameters_section_in_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("copy {source} {destination}").WithHandler((string source, string destination) => "copied").WithDescription("Copy files").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["copy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Parameters").ShouldBeTrue();
    testTerminal.OutputContains("source").ShouldBeTrue();
    testTerminal.OutputContains("destination").ShouldBeTrue();
  }

  public static async Task Should_show_parameter_descriptions_in_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<ForkEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["fork", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Parameters").ShouldBeTrue();
    testTerminal.OutputContains("source").ShouldBeTrue();
    testTerminal.OutputContains("Description").ShouldBeTrue();
    testTerminal.OutputContains("Source repository identifier").ShouldBeTrue();
  }

  public static async Task Should_not_show_description_column_when_no_parameter_descriptions()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("move {source} {destination}")
        .WithHandler((string source, string destination) => "moved")
        .WithDescription("Move files")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["move", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Parameters").ShouldBeTrue();
    testTerminal.OutputContains("source").ShouldBeTrue();
    testTerminal.OutputContains("destination").ShouldBeTrue();
    testTerminal.OutputContains("Description").ShouldBeFalse();
  }

  public static async Task Should_show_options_section_in_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run --verbose?").WithHandler((bool verbose) => "ran").WithDescription("Run something").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Options").ShouldBeTrue();
    testTerminal.OutputContains("--verbose").ShouldBeTrue();
  }

  public static async Task Should_not_execute_handler_when_help_requested()
  {
    StaticFlags.DangerousHandlerExecuted = false;

    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("dangerous").WithHandler(StaticFlags.DangerousHandler).WithDescription("A dangerous command").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["dangerous", "--help"]);

    exitCode.ShouldBe(0);
    StaticFlags.DangerousHandlerExecuted.ShouldBeFalse();
  }

  public static async Task Should_show_help_for_multiple_routes_with_same_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy")
        .WithHandler(() => "simple deploy")
        .WithDescription("Simple deploy")
        .WithExample("deploy", "Run a simple deploy")
        .Done()
      .Map("deploy {env} --force,-f?")
        .WithHandler((string env, bool force) => "deploy to " + env)
        .WithDescription("Deploy to environment")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Simple deploy").ShouldBeTrue();
    testTerminal.OutputContains("Deploy to environment").ShouldBeTrue();
    testTerminal.OutputContains("deploy {env}").ShouldBeTrue();
    testTerminal.OutputContains("Parameters:").ShouldBeTrue();
    testTerminal.OutputContains("env").ShouldBeTrue();
    testTerminal.OutputContains("Options:").ShouldBeTrue();
    testTerminal.OutputContains("--force").ShouldBeTrue();
    testTerminal.OutputContains("-f").ShouldBeTrue();
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("Run a simple deploy").ShouldBeTrue();
    AssertHelpOrder(testTerminal.Output, "Deploy to environment", "Simple deploy");
  }

  private static void AssertHelpOrder(string output, string earlier, string later)
  {
    int earlierIndex = output.IndexOf(earlier, StringComparison.Ordinal);
    int laterIndex = output.IndexOf(later, StringComparison.Ordinal);
    earlierIndex.ShouldBeGreaterThanOrEqualTo(0);
    laterIndex.ShouldBeGreaterThan(earlierIndex);
  }
}

public static class StaticFlags
{
  public static bool DangerousHandlerExecuted { get; set; }

  public static string DangerousHandler()
  {
    DangerousHandlerExecuted = true;
    return "executed";
  }
}

[NuruRoute("fork", Description = "Fork a repository")]
public sealed class ForkEndpoint : ICommand<Unit>
{
  [Parameter(Description = "Source repository identifier")]
  public required string Source { get; set; }

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<ForkEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(ForkEndpoint command, CancellationToken ct)
    {
      await terminal.WriteLineAsync($"forked {command.Source}").ConfigureAwait(false);
      return default;
    }
  }
}

}
