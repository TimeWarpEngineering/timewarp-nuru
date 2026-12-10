#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter

#region Purpose
// Reproduction of Issue #179: [NuruRoute("")] endpoint with REQUIRED parameter
// and option intercepts --help instead of showing help.
// The handler executes with --help consumed as the parameter value.
#endregion

#region Design
// Scenario: an endpoint with [NuruRoute("")], a required [Parameter] and an [Option]. --help must not be
// consumed as the required parameter value.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class Issue179RequiredParamTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Issue179RequiredParamTests>();

  public static async Task Should_show_help_not_execute_handler()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("getleads")
      .Map<Issue179DefaultEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("handler-executed").ShouldBeFalse("Handler should NOT execute when --help is requested");
    testTerminal.OutputContains("getleads").ShouldBeTrue("Help output should contain app name");
  }
}

}

[NuruRoute("", Description = "Default action")]
public sealed class Issue179DefaultEndpoint : ICommand<Unit>
{
  [Parameter(Description = "Some input")]
  public string Input { get; set; } = string.Empty;

  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<Issue179DefaultEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(Issue179DefaultEndpoint command, CancellationToken ct)
    {
      await terminal.WriteLineAsync($"handler-executed: Input={command.Input}").ConfigureAwait(false);
      return default;
    }
  }
}
