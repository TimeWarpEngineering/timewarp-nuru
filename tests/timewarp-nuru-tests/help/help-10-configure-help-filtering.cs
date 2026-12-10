#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Kanban 470-001: ConfigureHelp filters are extracted into HelpModel and applied by HelpEmitter.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class ConfigureHelpFilteringTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ConfigureHelpFilteringTests>();

  public static async Task Should_exclude_routes_matching_wildcard_patterns()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .ConfigureHelp(options => options.ExcludePatterns = ["h10-*-debug"])
      .Map("h10-keep").WithHandler(() => "ok").WithDescription("Keep this").Done()
      .Map("h10-secret-debug").WithHandler(() => "dbg").WithDescription("Hide this").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("h10-keep").ShouldBeTrue();
    testTerminal.OutputContains("Keep this").ShouldBeTrue();
    testTerminal.OutputContains("h10-secret-debug").ShouldBeFalse();
    testTerminal.OutputContains("Hide this").ShouldBeFalse();
  }

  public static async Task Should_hide_per_command_help_rows_by_default()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h10-status").WithHandler(() => "ok").WithDescription("Show status").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("h10-status").ShouldBeTrue();
    testTerminal.OutputContains("h10-status --help").ShouldBeFalse();
  }

  public static async Task Should_list_per_command_help_rows_when_enabled()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .ConfigureHelp(options => options.ShowPerCommandHelpRoutes = true)
      .Map("h10-listed").WithHandler(() => "ok").WithDescription("Listed command").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("h10-listed --help").ShouldBeTrue();
    testTerminal.OutputContains("Show help for this command").ShouldBeTrue();
  }

  public static async Task Should_list_repl_commands_in_cli_help_when_enabled()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .ConfigureHelp(options => options.ShowReplCommandsInCli = true)
      .Map("h10-repl-cmd").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("REPL:").ShouldBeTrue();
    testTerminal.OutputContains("clear-history").ShouldBeTrue();
  }

  public static async Task Should_list_completion_routes_when_enabled()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .EnableCompletion()
      .ConfigureHelp(options => options.ShowCompletionRoutes = true)
      .Map("h10-comp-cmd").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("--generate-completion").ShouldBeTrue();
    testTerminal.OutputContains("--install-completion").ShouldBeTrue();
    testTerminal.OutputContains("__complete").ShouldBeTrue();
  }

  public static async Task Should_hide_completion_routes_by_default()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .EnableCompletion()
      .Map("h10-comp-hidden").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("__complete").ShouldBeFalse();
    testTerminal.OutputContains("--generate-completion").ShouldBeFalse();
    testTerminal.OutputContains("--install-completion").ShouldBeFalse();
  }

  public static async Task Should_list_helper_option_that_is_not_a_help_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h10-run --helper").WithHandler(() => "ok").WithDescription("Run helper tool").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("h10-run").ShouldBeTrue();
    testTerminal.OutputContains("Run helper tool").ShouldBeTrue();
  }
}

}
