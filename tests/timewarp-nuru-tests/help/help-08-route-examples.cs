#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 464: Examples support for route help and capabilities.
// Validates that [NuruRouteExample] (Endpoint DSL) and .WithExample() (Fluent DSL) render
// an "Examples:" section after the Options block in per-route "command --help" output,
// one full-width line per example (command, then optional dimmed description) - not a
// table, so an example command stays on one line where a table cell would wrap it in a
// narrow terminal.
#endregion

#region Design
// Examples render after Options.
// .WithExample(description: ..., command: ...) with both arguments named and reordered must not swap command
// and description in rendering.
// Examples are emitted as plain string literals (EmitterStringUtils.EscapeForStringLiteral), so quotes, braces
// and backslashes must compile and render verbatim, not as interpolation holes or broken string literals.
// A route with no [NuruRouteExample] and no .WithExample() renders no Examples section.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class RouteExamplesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RouteExamplesTests>();

  public static async Task Should_show_examples_section_via_attribute()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H08DeployEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue("Should show Examples header");
    testTerminal.OutputContains("h08-deploy prod").ShouldBeTrue("Should show first example command");
    testTerminal.OutputContains("Deploy to production").ShouldBeTrue("Should show first example description");
    testTerminal.OutputContains("h08-deploy staging --dry-run").ShouldBeTrue("Should show second example command (no description)");
  }

  public static async Task Should_show_examples_after_options_section()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H08BuildEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-build", "--help"]);
    string output = testTerminal.AllOutput;

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Options:").ShouldBeTrue();
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    int optionsIndex = output.IndexOf("Options:", StringComparison.Ordinal);
    int examplesIndex = output.IndexOf("Examples:", StringComparison.Ordinal);
    (examplesIndex > optionsIndex).ShouldBeTrue("Examples section should render after Options section");
  }

  public static async Task Should_show_example_via_fluent_with_description()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h08-fluent-cmd")
        .WithHandler(() => "ok")
        .WithExample("h08-fluent-cmd --verbose", "Run verbosely")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-fluent-cmd", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("h08-fluent-cmd --verbose").ShouldBeTrue();
    testTerminal.OutputContains("Run verbosely").ShouldBeTrue();
  }

  public static async Task Should_show_example_via_fluent_without_description()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h08-fluent-nodesc")
        .WithHandler(() => "ok")
        .WithExample("h08-fluent-nodesc")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-fluent-nodesc", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("h08-fluent-nodesc").ShouldBeTrue();
  }

  public static async Task Should_show_example_via_fluent_with_out_of_order_named_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h08-fluent-namedargs")
        .WithHandler(() => "ok")
        .WithExample(description: "Run verbosely", command: "h08-fluent-namedargs --verbose")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-fluent-namedargs", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("  h08-fluent-namedargs --verbose").ShouldBeTrue("Command should render on the example line, unswapped");
    testTerminal.OutputContains("Run verbosely".Dim()).ShouldBeTrue("Description should render as the dimmed line, unswapped");
    testTerminal.OutputContains("  Run verbosely").ShouldBeFalse("Description must not render as the (undimmed) command line");
  }

  public static async Task Should_show_examples_via_fluent_in_group()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("h08-grp")
        .Map("status")
          .WithHandler(() => "ok")
          .WithExample("h08-grp status", "Check group status")
          .Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-grp", "status", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("h08-grp status").ShouldBeTrue();
    testTerminal.OutputContains("Check group status").ShouldBeTrue();
  }

  public static async Task Should_not_show_examples_section_when_none_declared()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h08-status").WithHandler(() => "ok").WithDescription("Show status").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-status", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Show status").ShouldBeTrue();
    testTerminal.OutputContains("Examples:").ShouldBeFalse("Should not show Examples header when no examples declared");
  }

  public static async Task Should_render_special_characters_in_examples_verbatim()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H08SpecialCharsEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h08-tool", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("h08-tool \"quoted\" {arg}").ShouldBeTrue("Example command with quotes/braces should render verbatim");
    testTerminal.OutputContains("Path: C:\\tools\\thing").ShouldBeTrue("Example description with backslashes should render verbatim");
  }
}

[NuruRoute("h08-deploy", Description = "Deploy to an environment")]
[NuruRouteExample("h08-deploy prod", Description = "Deploy to production")]
[NuruRouteExample("h08-deploy staging --dry-run")]
public sealed class H08DeployEndpoint : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<H08DeployEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H08DeployEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("h08-build", Description = "Build a project")]
[NuruRouteExample("h08-build --verbose", Description = "Build with verbose output")]
public sealed class H08BuildEndpoint : ICommand<Unit>
{
  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  public sealed class Handler : IRequestHandler<H08BuildEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H08BuildEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("h08-tool", Description = "A tool with special characters in its examples")]
[NuruRouteExample("h08-tool \"quoted\" {arg}", Description = "Path: C:\\tools\\thing")]
public sealed class H08SpecialCharsEndpoint : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<H08SpecialCharsEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H08SpecialCharsEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

}
