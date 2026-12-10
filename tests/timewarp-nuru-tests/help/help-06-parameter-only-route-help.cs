#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests for Task #433: Parameter-only routes (e.g., "{searchTerm}") intercept built-in flags.
// A route with only a parameter and no literals was consuming --help as a parameter value
// instead of showing help. This tests the fix for that bug.
#endregion

#region Design
// Routes made only of parameters (single, multiple, optional, catch-all) must not intercept --help, -h or
// --version, and still work with valid arguments.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class ParameterOnlyRouteHelpTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ParameterOnlyRouteHelpTests>();

  public static async Task Should_show_help_not_execute_handler_for_single_parameter_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("getleads")
      .Map("{searchTerm}").WithHandler((string searchTerm) => $"Searching for: {searchTerm}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Searching for: --help").ShouldBeFalse("Handler should NOT execute with --help as parameter");
    testTerminal.OutputContains("getleads").ShouldBeTrue("Help should show app name");
    testTerminal.OutputContains("searchTerm").ShouldBeTrue("Help should show parameter name");
  }

  public static async Task Should_show_help_with_short_form_for_parameter_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("getleads")
      .Map("{searchTerm}").WithHandler((string searchTerm) => $"Searching for: {searchTerm}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["-h"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Searching for: -h").ShouldBeFalse("Handler should NOT execute with -h as parameter");
    testTerminal.OutputContains("getleads").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_version_for_parameter_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("getleads")
      .Map("{searchTerm}").WithHandler((string searchTerm) => $"Searching for: {searchTerm}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--version"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Searching for: --version").ShouldBeFalse("Handler should NOT execute with --version as parameter");
  }

  public static async Task Should_execute_parameter_route_with_valid_arg()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("getleads")
      .Map("{searchTerm}").WithHandler((string searchTerm) => $"Searching for: {searchTerm}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["electricians"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Searching for: electricians").ShouldBeTrue("Handler should execute with valid parameter");
  }

  public static async Task Should_show_help_for_multiple_parameters_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("catalog")
      .Map("{category} {item}").WithHandler((string category, string item) => $"Category: {category}, Item: {item}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Category: --help").ShouldBeFalse("Handler should NOT execute");
    testTerminal.OutputContains("catalog").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_help_for_optional_parameter_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("search")
      .Map("{searchTerm?}").WithHandler((string? searchTerm) => $"Search: {searchTerm ?? "(none)"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Search: --help").ShouldBeFalse("Handler should NOT execute");
    testTerminal.OutputContains("search").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_help_for_catch_all_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("passthru")
      .Map("{*args}").WithHandler((string[] args) => $"Args: {string.Join(" ", args)}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Args: --help").ShouldBeFalse("Handler should NOT execute");
    testTerminal.OutputContains("passthru").ShouldBeTrue("Help should show app name");
  }
}

}
