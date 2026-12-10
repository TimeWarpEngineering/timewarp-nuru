#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Tests per-route help for commands that share a leading literal prefix (Kanban #370).
// Validates "deploy --help" lists every route with that prefix, most specific first, and excludes near-prefix and other-group routes.
#endregion

#region Design
// A single match keeps the per-route layout and does not repeat the route.
// WithGroupPrefix("deploy") plus "" and "{env}" share the literal prefix "deploy". A longer subcommand such as
// "deploy status" has a longer literal prefix and stays out of this invocation. "deployment" is a different
// literal from "deploy".
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.HelpSharedPrefix
{

[TestTag("Help")]
public class PerRouteHelpSharedPrefixTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PerRouteHelpSharedPrefixTests>();

  public static async Task Should_keep_single_route_help_when_only_one_route_matches_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("archive {box}")
        .WithHandler((string box) => "archived " + box)
        .WithDescription("Archive a box")
        .Done()
      .Map("deployment")
        .WithHandler(() => "created")
        .WithDescription("Create a deployment")
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["archive", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Archive a box").ShouldBeTrue();
    testTerminal.OutputContains("Parameters:").ShouldBeTrue();
    testTerminal.OutputContains("box").ShouldBeTrue();
    testTerminal.OutputContains("Create a deployment").ShouldBeFalse();
    int first = testTerminal.Output.IndexOf("Archive a box", StringComparison.Ordinal);
    int last = testTerminal.Output.LastIndexOf("Archive a box", StringComparison.Ordinal);
    first.ShouldBeGreaterThanOrEqualTo(0);
    last.ShouldBe(first);
  }

  public static async Task Should_show_per_route_help_for_group_prefix_routes()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("deploy")
        .Map("")
          .WithHandler(() => "simple")
          .WithDescription("Grouped simple deploy")
          .Done()
        .Map("{env}")
          .WithHandler((string env) => "to " + env)
          .WithDescription("Grouped deploy to environment")
          .Done()
        .Map("status")
          .WithHandler(() => "status")
          .WithDescription("Show deploy status")
          .Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Grouped simple deploy").ShouldBeTrue();
    testTerminal.OutputContains("Grouped deploy to environment").ShouldBeTrue();
    testTerminal.OutputContains("deploy {env}").ShouldBeTrue();
    testTerminal.OutputContains("Parameters:").ShouldBeTrue();
    testTerminal.OutputContains("env").ShouldBeTrue();
    testTerminal.OutputContains("deploy commands:").ShouldBeFalse();
    testTerminal.OutputContains("Show deploy status").ShouldBeFalse();
    AssertHelpOrder(testTerminal.Output, "Grouped deploy to environment", "Grouped simple deploy");
  }

  public static async Task Should_not_treat_near_prefix_or_longer_command_as_same_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "simple").WithDescription("Simple deploy").Done()
      .Map("deploy {env}").WithHandler((string env) => "to " + env).WithDescription("Deploy to environment").Done()
      .Map("deployment").WithHandler(() => "created").WithDescription("Create a deployment").Done()
      .Map("deployment {name}").WithHandler((string name) => "named " + name).WithDescription("Name a deployment").Done()
      .Map("deploy status").WithHandler(() => "status").WithDescription("Show deploy status").Done()
      .Map("deploy status {id}").WithHandler((string id) => "status " + id).WithDescription("Show one deploy status").Done()
      .Build();

    int deployExitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    deployExitCode.ShouldBe(0);
    testTerminal.OutputContains("Simple deploy").ShouldBeTrue();
    testTerminal.OutputContains("Deploy to environment").ShouldBeTrue();
    testTerminal.OutputContains("Create a deployment").ShouldBeFalse();
    testTerminal.OutputContains("Name a deployment").ShouldBeFalse();
    testTerminal.OutputContains("Show deploy status").ShouldBeFalse();
    testTerminal.OutputContains("Show one deploy status").ShouldBeFalse();
    AssertHelpOrder(testTerminal.Output, "Deploy to environment", "Simple deploy");
  }

  public static async Task Should_show_help_for_near_prefix_on_its_own()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "simple").WithDescription("Simple deploy").Done()
      .Map("deploy {env}").WithHandler((string env) => "to " + env).WithDescription("Deploy to environment").Done()
      .Map("deployment").WithHandler(() => "created").WithDescription("Create a deployment").Done()
      .Map("deployment {name}").WithHandler((string name) => "named " + name).WithDescription("Name a deployment").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deployment", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Create a deployment").ShouldBeTrue();
    testTerminal.OutputContains("Name a deployment").ShouldBeTrue();
    testTerminal.OutputContains("Simple deploy").ShouldBeFalse();
    testTerminal.OutputContains("Deploy to environment").ShouldBeFalse();
    AssertHelpOrder(testTerminal.Output, "Name a deployment", "Create a deployment");
  }

  public static async Task Should_show_help_for_longer_shared_literal_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "simple").WithDescription("Simple deploy").Done()
      .Map("deploy status").WithHandler(() => "status").WithDescription("Show deploy status").Done()
      .Map("deploy status {id}").WithHandler((string id) => "status " + id).WithDescription("Show one deploy status").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "status", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Show deploy status").ShouldBeTrue();
    testTerminal.OutputContains("Show one deploy status").ShouldBeTrue();
    testTerminal.OutputContains("Simple deploy").ShouldBeFalse();
    AssertHelpOrder(testTerminal.Output, "Show one deploy status", "Show deploy status");
  }

  public static async Task Should_not_list_same_command_from_another_group()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "top").WithDescription("Top-level simple deploy").Done()
      .Map("deploy {env}").WithHandler((string env) => "to " + env).WithDescription("Top-level deploy to environment").Done()
      .WithGroupPrefix("git")
        .Map("deploy").WithHandler(() => "git").WithDescription("Git deploy subcommand").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Top-level simple deploy").ShouldBeTrue();
    testTerminal.OutputContains("Top-level deploy to environment").ShouldBeTrue();
    testTerminal.OutputContains("Git deploy subcommand").ShouldBeFalse();
  }

  public static async Task Should_keep_grouped_command_help_on_its_own_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "top").WithDescription("Top-level simple deploy").Done()
      .WithGroupPrefix("git")
        .Map("deploy").WithHandler(() => "git").WithDescription("Git deploy subcommand").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "deploy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Git deploy subcommand").ShouldBeTrue();
    testTerminal.OutputContains("Top-level simple deploy").ShouldBeFalse();
  }

  public static async Task Should_show_help_for_endpoint_routes_with_same_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<H370PackEndpoint>()
      .Map<H370PackFeedEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h370-pack", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Pack locally").ShouldBeTrue();
    testTerminal.OutputContains("Pack for a feed").ShouldBeTrue();
    testTerminal.OutputContains("Parameters:").ShouldBeTrue();
    testTerminal.OutputContains("feed").ShouldBeTrue();
    testTerminal.OutputContains("Target feed").ShouldBeTrue();
    testTerminal.OutputContains("Options:").ShouldBeTrue();
    testTerminal.OutputContains("--force").ShouldBeTrue();
    testTerminal.OutputContains("Examples:").ShouldBeTrue();
    testTerminal.OutputContains("Pack the default output").ShouldBeTrue();
    AssertHelpOrder(testTerminal.Output, "Pack for a feed", "Pack locally");
  }

  private static void AssertHelpOrder(string output, string earlier, string later)
  {
    int earlierIndex = output.IndexOf(earlier, StringComparison.Ordinal);
    int laterIndex = output.IndexOf(later, StringComparison.Ordinal);
    earlierIndex.ShouldBeGreaterThanOrEqualTo(0);
    laterIndex.ShouldBeGreaterThan(earlierIndex);
  }
}

[NuruRoute("h370-pack", Description = "Pack locally")]
[NuruRouteExample("h370-pack", Description = "Pack the default output")]
public sealed class H370PackEndpoint : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<H370PackEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H370PackEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("h370-pack", Description = "Pack for a feed")]
public sealed class H370PackFeedEndpoint : ICommand<Unit>
{
  [Parameter(Description = "Target feed")]
  public required string Feed { get; set; }

  [Option("force", "f", Description = "Overwrite an existing package")]
  public bool Force { get; set; }

  public sealed class Handler : IRequestHandler<H370PackFeedEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(H370PackFeedEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

}
