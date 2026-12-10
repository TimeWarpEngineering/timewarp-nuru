#!/usr/bin/env -S dotnet --

#region Purpose
// Pins consumer override of the built-in --version route (task 129).
#endregion

#region Design
// User routes override the built-in --version handler, including a --version,-v alias; the generator must emit
// user routes before built-in handlers.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class VersionRouteOverrideTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<VersionRouteOverrideTests>();

  public static async Task Consumer_can_override_version_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("--version").WithHandler(() => "custom-version-output").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--version"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("custom-version-output").ShouldBeTrue();
  }

  public static async Task Consumer_can_override_version_route_with_short_alias()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("--version,-v").WithHandler(() => "custom-version-alias").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["-v"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("custom-version-alias").ShouldBeTrue();
  }
}

}
