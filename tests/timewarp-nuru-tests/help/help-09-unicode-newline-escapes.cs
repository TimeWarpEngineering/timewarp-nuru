#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression test for kanban 465: EmitterStringUtils.EscapeForStringLiteral must escape
// U+0085 (NEL), U+2028 (LINE SEPARATOR), and U+2029 (PARAGRAPH SEPARATOR) as \u0085 /
// \u2028 / \u2029 in generated C# string literals. Unescaped, these characters are line
// terminators in C# and break the generated code. After escaping, runtime help output and
// --capabilities JSON still contain the raw characters (the compiler re-interprets the
// escapes). Covers fluent descriptions/examples and [NuruRoute]/[NuruRouteExample].
#endregion

#region Design
// Descriptions and examples containing U+2028, U+0085 and U+2029 only compile when the generator escapes them,
// and must appear as raw characters in --help and --capabilities output.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class UnicodeNewlineEscapesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnicodeNewlineEscapesTests>();

  public static async Task Should_render_fluent_route_description_with_line_separator()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("h09fluentdesc")
      .Map("h09-fluent-ls")
        .WithHandler(() => "ok")
        .WithDescription("before\u2028after")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("before\u2028after").ShouldBeTrue("Route description with U+2028 should render raw character");
  }

  public static async Task Should_render_fluent_example_with_unicode_newlines()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h09-fluent-ex")
        .WithHandler(() => "ok")
        .WithExample("h09-fluent-ex\u2028cmd", "ex\u0085desc\u2029end")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h09-fluent-ex", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("h09-fluent-ex\u2028cmd").ShouldBeTrue("Example command with U+2028 should render raw character");
    testTerminal.OutputContains("ex\u0085desc\u2029end").ShouldBeTrue("Example description with U+0085/U+2029 should render raw characters");
  }

  public static async Task Should_render_endpoint_route_help_with_unicode_newlines()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H09UnicodeEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h09-endpoint", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("route\u2028desc").ShouldBeTrue("Route description with U+2028 should render raw character");
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("h09-endpoint\u2028run").ShouldBeTrue("Example command with U+2028 should render raw character");
    testTerminal.OutputContains("nel\u0085sep\u2029para").ShouldBeTrue("Example description with U+0085/U+2029 should render raw characters");
  }

  public static async Task Should_roundtrip_unicode_newlines_via_capabilities_json()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H09UnicodeEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(
      output,
      CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    exitCode.ShouldBe(0);
    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability endpointCapability = capabilitiesResponse.Endpoints.First(e => e.Pattern.Contains("h09-endpoint"));
    endpointCapability.Description.ShouldBe("route\u2028desc");
    endpointCapability.Examples.ShouldNotBeNull();
    endpointCapability.Examples!.Count.ShouldBe(1);
    endpointCapability.Examples[0].Command.ShouldBe("h09-endpoint\u2028run");
    endpointCapability.Examples[0].Description.ShouldBe("nel\u0085sep\u2029para");
  }
}

[NuruRoute("h09-endpoint", Description = "route\u2028desc")]
[NuruRouteExample("h09-endpoint\u2028run", Description = "nel\u0085sep\u2029para")]
public sealed class H09UnicodeEndpoint : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<H09UnicodeEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H09UnicodeEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

}
