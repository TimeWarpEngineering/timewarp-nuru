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
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env}").WithHandler((string env) => "Deployed to " + env).WithDescription("Deploy to an environment").Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("deploy").ShouldBeTrue();
    terminal.OutputContains("env").ShouldBeTrue();
    terminal.OutputContains("Deploy to an environment").ShouldBeTrue();
  }

  public static async Task Should_show_route_specific_help_with_short_form()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build {project}").WithHandler((string project) => "Built " + project).WithDescription("Build a project").Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "-h"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("build").ShouldBeTrue();
    terminal.OutputContains("project").ShouldBeTrue();
    terminal.OutputContains("Build a project").ShouldBeTrue();
  }

  public static async Task Should_show_full_app_help_for_standalone_help_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("myapp")
      .Map("deploy {env}").WithHandler((string env) => "Deployed").WithDescription("Deploy command").Done()
      .Map("build {project}").WithHandler((string project) => "Built").WithDescription("Build command").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("myapp").ShouldBeTrue();
    terminal.OutputContains("deploy").ShouldBeTrue();
    terminal.OutputContains("build").ShouldBeTrue();
  }

  public static async Task Should_show_grouped_command_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "Set " + key + "=" + value).WithDescription("Set a config value").Done()
        .Map("get {key}").WithHandler((string key) => "Got " + key).WithDescription("Get a config value").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["config", "set", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("config").ShouldBeTrue();
    terminal.OutputContains("set").ShouldBeTrue();
    terminal.OutputContains("key").ShouldBeTrue();
    terminal.OutputContains("value").ShouldBeTrue();
    terminal.OutputContains("Set a config value").ShouldBeTrue();
  }

  public static async Task Should_show_options_in_route_specific_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env} --force,-f? --dry-run,-d?").WithHandler((string env, bool force, bool dryRun) => "done").WithDescription("Deploy with options").Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("deploy").ShouldBeTrue();
    terminal.OutputContains("env").ShouldBeTrue();
    terminal.OutputContains("--force").ShouldBeTrue();
    terminal.OutputContains("-f").ShouldBeTrue();
    terminal.OutputContains("--dry-run").ShouldBeTrue();
    terminal.OutputContains("-d").ShouldBeTrue();
  }

  public static async Task Should_show_parameters_section_in_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("copy {source} {destination}").WithHandler((string source, string destination) => "copied").WithDescription("Copy files").Done()
      .Build();

    int exitCode = await app.RunAsync(["copy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters").ShouldBeTrue();
    terminal.OutputContains("source").ShouldBeTrue();
    terminal.OutputContains("destination").ShouldBeTrue();
  }

  public static async Task Should_show_parameter_descriptions_in_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<ForkEndpoint>()
      .Build();

    int exitCode = await app.RunAsync(["fork", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters").ShouldBeTrue();
    terminal.OutputContains("source").ShouldBeTrue();
    terminal.OutputContains("Description").ShouldBeTrue();
    terminal.OutputContains("Source repository identifier").ShouldBeTrue();
  }

  public static async Task Should_not_show_description_column_when_no_parameter_descriptions()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("move {source} {destination}")
        .WithHandler((string source, string destination) => "moved")
        .WithDescription("Move files")
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["move", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters").ShouldBeTrue();
    terminal.OutputContains("source").ShouldBeTrue();
    terminal.OutputContains("destination").ShouldBeTrue();
    terminal.OutputContains("Description").ShouldBeFalse();
  }

  public static async Task Should_show_options_section_in_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("run --verbose?").WithHandler((bool verbose) => "ran").WithDescription("Run something").Done()
      .Build();

    int exitCode = await app.RunAsync(["run", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Options").ShouldBeTrue();
    terminal.OutputContains("--verbose").ShouldBeTrue();
  }

  public static async Task Should_not_execute_handler_when_help_requested()
  {
    StaticFlags.DangerousHandlerExecuted = false;

    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("dangerous").WithHandler(StaticFlags.DangerousHandler).WithDescription("A dangerous command").Done()
      .Build();

    int exitCode = await app.RunAsync(["dangerous", "--help"]);

    exitCode.ShouldBe(0);
    StaticFlags.DangerousHandlerExecuted.ShouldBeFalse();
  }

  public static async Task Should_show_help_for_multiple_routes_with_same_prefix()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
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

    int exitCode = await app.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Simple deploy").ShouldBeTrue();
    terminal.OutputContains("Deploy to environment").ShouldBeTrue();
    terminal.OutputContains("deploy {env}").ShouldBeTrue();
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("env").ShouldBeTrue();
    terminal.OutputContains("Options:").ShouldBeTrue();
    terminal.OutputContains("--force").ShouldBeTrue();
    terminal.OutputContains("-f").ShouldBeTrue();
    terminal.OutputContains("Examples:").ShouldBeTrue();
    terminal.OutputContains("Run a simple deploy").ShouldBeTrue();
    AssertHelpOrder(terminal.Output, "Deploy to environment", "Simple deploy");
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
