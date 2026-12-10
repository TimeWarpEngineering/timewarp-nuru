#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding
#pragma warning disable CA1849 // Call async methods when in async method

#region Purpose
// Tests for Issue #179: [NuruRoute("")] endpoint default routes intercepting --help.
// Validates that --help works correctly when a default route is defined via endpoint DSL.
// Ensures endpoint-based default routes behave identically to fluent API default routes.
#endregion

#region Design
// An endpoint with [NuruRoute("")] and a parameter or option must not intercept --help.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class EndpointDefaultRouteHelpTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EndpointDefaultRouteHelpTests>();

  public static async Task Should_show_help_when_endpoint_default_route_with_parameter_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .Map<DefaultEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --help is requested");
    testTerminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_show_help_when_endpoint_default_route_with_option_exists()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .Map<DefaultEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("default-handler-executed").ShouldBeFalse("Default handler should NOT execute when --help is requested");
    testTerminal.OutputContains("testapp").ShouldBeTrue("Help should show app name");
  }

  public static async Task Should_execute_endpoint_default_route_with_empty_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<DefaultEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Input: (none)").ShouldBeTrue("Default handler should execute with empty args");
  }

  public static async Task Should_execute_endpoint_default_route_with_positional_arg()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<DefaultEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test-value"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Input: test-value").ShouldBeTrue("Default handler should execute with parameter");
  }
}

}

[NuruRoute("", Description = "Default action with optional input and verbose option")]
public sealed class DefaultEndpoint : ICommand<Unit>
{
  [Parameter(Description = "Optional input value")]
  public string? Input { get; set; }

  [Option("verbose", "v", Description = "Enable verbose output")]
  public bool Verbose { get; set; }

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<DefaultEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(DefaultEndpoint command, CancellationToken ct)
    {
      string input = command.Input ?? "(none)";
      await terminal.WriteLineAsync($"default-handler-executed: Input: {input}, Verbose: {command.Verbose}").ConfigureAwait(false);
      return default;
    }
  }
}