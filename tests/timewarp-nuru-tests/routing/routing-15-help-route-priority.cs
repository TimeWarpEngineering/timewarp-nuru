#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that auto-generated --help routes do not match ahead of user routes with optional flags (task 356).
#endregion

#region Design
// Auto-generated --help routes must not match before user-defined routes with optional flags; invoking
// 'recent' runs the user's handler.
// Auto-generated help routes (using --help?) have the same specificity as user optional flags, 125 = 100
// literal + 25 optional, so insertion order is the tie-breaker.
// Per-route help (for example "recent --help") still matches when explicitly requested.
#endregion

#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class HelpRoutePriorityTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HelpRoutePriorityTests>();

  public static async Task Should_execute_user_route_not_help_when_optional_flag_omitted()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("recent --verbose?").WithHandler((bool verbose) => "user-executed").WithDescription("Show recent items").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["recent"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("user-executed").ShouldBeTrue();
  }

  public static async Task Should_show_help_when_help_flag_explicitly_provided()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("recent --verbose?").WithHandler((bool verbose) => "user-executed").WithDescription("Show recent items").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["recent", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("user-executed").ShouldBeFalse();
    terminal.OutputContains("Show recent items").ShouldBeTrue();
  }

  public static async Task Should_execute_user_route_when_optional_flag_provided()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("recent --verbose?").WithHandler((bool verbose) => verbose ? "verbose-true" : "verbose-false").WithDescription("Show recent items").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["recent", "--verbose"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("verbose-true").ShouldBeTrue();
  }

  public static async Task Should_prefer_user_route_over_help_with_multiple_optional_flags()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("list --all? --verbose?").WithHandler((bool all, bool verbose) => "user-executed").WithDescription("List items").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["list"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("user-executed").ShouldBeTrue();
  }

  public static async Task Help_routes_with_optional_marker_match_user_optional_specificity()
  {
    CompiledRoute helpRoute = PatternParser.Parse("recent --help?");
    CompiledRoute verboseRoute = PatternParser.Parse("recent --verbose?");

    helpRoute.Specificity.ShouldBe(verboseRoute.Specificity);

    await Task.CompletedTask;
  }
}

}
