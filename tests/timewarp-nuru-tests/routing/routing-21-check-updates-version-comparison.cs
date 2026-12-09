#!/usr/bin/env -S dotnet --

#region Purpose
// Pins registration of the --check-updates route through AddCheckUpdatesRoute() (task 132).
#endregion

#region Design
// --check-updates is opt-in via AddCheckUpdatesRoute(); without it the argument is an Unknown command. A
// custom handler overrides the built-in one.
// The actual update check may fail without RepositoryUrl metadata; the tests only require that the route
// matches.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class CheckUpdatesRouteTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CheckUpdatesRouteTests>();

  public static async Task Check_updates_route_runs_when_enabled()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddCheckUpdatesRoute()
      .Build();

    int exitCode = await app.RunAsync(["--check-updates"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Unknown command").ShouldBeFalse();
  }

  public static async Task Consumer_can_override_check_updates_route()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddCheckUpdatesRoute()
      .Map("--check-updates").WithHandler(() => "custom-check-updates").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["--check-updates"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("custom-check-updates").ShouldBeTrue();
  }

  public static async Task Check_updates_not_available_without_opt_in()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Build();

    int exitCode = await app.RunAsync(["--check-updates"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Unknown command").ShouldBeTrue();
  }
}

}
