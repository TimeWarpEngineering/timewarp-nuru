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
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("").WithHandler(() => "default-handler-executed").WithDescription("Default route").AsQuery().Done()
      .Map("greet {name}").WithHandler((string name) => $"Hello {name}").WithDescription("Greet someone").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --help is requested");
    terminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
    terminal.OutputContains("greet").ShouldBeTrue("Help should list the greet command");
  }

  public static async Task Should_show_help_when_default_route_has_options()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("--verbose?").WithHandler((bool verbose) => verbose ? "verbose-on" : "verbose-off").WithDescription("Default with verbose option").AsQuery().Done()
      .Map("status").WithHandler(() => "status-ok").WithDescription("Show status").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("verbose-on").ShouldBeFalse("Default handler should NOT execute");
    terminal.OutputContains("verbose-off").ShouldBeFalse("Default handler should NOT execute");
    terminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
    terminal.OutputContains("status").ShouldBeTrue("Help should list the status command");
  }

  public static async Task Should_execute_default_route_with_empty_args()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("").WithHandler(() => "default-executed").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync([]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("default-executed").ShouldBeTrue("Default handler should execute with empty args");
  }

  public static async Task Should_show_help_with_short_form_when_default_route_exists()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("").WithHandler(() => "default-handler-executed").WithDescription("Default route").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["-h"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when -h is requested");
    terminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_version_when_default_route_exists()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("").WithHandler(() => "default-handler-executed").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["--version"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --version is requested");
  }

  public static async Task Should_show_capabilities_when_default_route_exists()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("").WithHandler(() => "default-handler-executed").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["--capabilities"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --capabilities is requested");
    terminal.OutputContains("{").ShouldBeTrue("Capabilities should output JSON");
  }
}

}
