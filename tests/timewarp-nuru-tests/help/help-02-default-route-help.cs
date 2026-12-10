#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests for Bug #403: Default route [NuruRoute("")] prevents --help from working.
// Validates that --help works correctly even when a default route is registered.
// Root cause: Default routes generate `routeArgs.Length >= 0` which is always true,
// catching --help before the built-in handler runs.
#endregion

#region Design
// A default route (empty pattern), with or without options, must not intercept --help, -h, --version or
// --capabilities; those still show their own output instead of running the default handler.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class DefaultRouteHelpTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DefaultRouteHelpTests>();

  public static async Task Should_show_help_when_default_route_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .Map("").WithHandler(() => "default-handler-executed").WithDescription("Default route").AsQuery().Done()
      .Map("greet {name}").WithHandler((string name) => $"Hello {name}").WithDescription("Greet someone").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --help is requested");
    testTerminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
    testTerminal.OutputContains("greet").ShouldBeTrue("Help should list the greet command");
  }

  public static async Task Should_show_help_when_default_route_has_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .Map("--verbose?").WithHandler((bool verbose) => verbose ? "verbose-on" : "verbose-off").WithDescription("Default with verbose option").AsQuery().Done()
      .Map("status").WithHandler(() => "status-ok").WithDescription("Show status").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose-on").ShouldBeFalse("Default handler should NOT execute");
    testTerminal.OutputContains("verbose-off").ShouldBeFalse("Default handler should NOT execute");
    testTerminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
    testTerminal.OutputContains("status").ShouldBeTrue("Help should list the status command");
  }

  public static async Task Should_execute_default_route_with_empty_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(() => "default-executed").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-executed").ShouldBeTrue("Default handler should execute with empty args");
  }

  public static async Task Should_show_help_with_short_form_when_default_route_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .Map("").WithHandler(() => "default-handler-executed").WithDescription("Default route").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["-h"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when -h is requested");
    testTerminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_version_when_default_route_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(() => "default-handler-executed").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--version"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --version is requested");
  }

  public static async Task Should_show_capabilities_when_default_route_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(() => "default-handler-executed").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--capabilities"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --capabilities is requested");
    testTerminal.OutputContains("{").ShouldBeTrue("Capabilities should output JSON");
  }
}

}
