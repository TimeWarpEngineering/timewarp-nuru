#!/usr/bin/env -S dotnet --

#region Purpose
// Pins which route wins when several routes could match the same arguments.
#endregion

#region Design
// Two overlapping routes such as "delay {ms:int}" and "delay {duration}" trigger NURU_R001 (overlapping type
// constraints). Use explicit subcommands like "delay-ms" and "delay-duration" instead of type-based
// disambiguation.
// More specific routes (for example with --tag) win over simpler ones; equal specificity with different
// literals matches only one.
#endregion

#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class RouteSelectionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RouteSelectionTests>();

  public static async Task Should_select_literal_over_parameter_git_status()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git status").WithHandler(() => "literal:git-status").AsQuery().Done()
      .Map("git {command}").WithHandler((string command) => $"param:{command}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["git", "status"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("literal:git-status").ShouldBeTrue();
    terminal.OutputContains("param:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_typed_parameter_delay_500()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("delay {ms:int}").WithHandler((int ms) => $"typed:{ms}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["delay", "500"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("typed:500").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_use_explicit_subcommands_for_different_types()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("delay-ms {ms:int}").WithHandler((int ms) => $"typed:{ms}").AsQuery().Done()
      .Map("delay-duration {duration}").WithHandler((string duration) => $"untyped:{duration}").AsQuery().Done()
      .Build();

    int exitCode1 = await app.RunAsync(["delay-ms", "500"]);
    exitCode1.ShouldBe(0);
    terminal.OutputContains("typed:500").ShouldBeTrue();

    terminal.ClearOutput();
    int exitCode2 = await app.RunAsync(["delay-duration", "5s"]);
    exitCode2.ShouldBe(0);
    terminal.OutputContains("untyped:5s").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_select_required_over_optional_deploy_prod()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env}").WithHandler((string env) => $"required:{env}").AsQuery().Done()
      .Map("deploy {env?}").WithHandler((string? env) => $"optional:{env}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("required:prod").ShouldBeTrue();
    terminal.OutputContains("optional:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_no_option_over_required_option_build()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build").WithHandler(() => "no-option:build").AsQuery().Done()
      .Map("build --config {m}").WithHandler((string m) => $"required-option:config={m}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("no-option:build").ShouldBeTrue();
    terminal.OutputContains("required-option:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_catch_all_fallback_git_push()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git status").WithHandler(() => "literal:git-status").AsQuery().Done()
      .Map("git commit").WithHandler(() => "literal:git-commit").AsQuery().Done()
      .Map("git {*args}").WithHandler((string[] args) => $"catchall:{string.Join(",", args)}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["git", "push"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("literal:").ShouldBeFalse();
    terminal.OutputContains("catchall:push").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_select_first_registered_on_equal_specificity_greet_Alice()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}").WithHandler((string name) => $"greet:{name}").AsQuery().Done()
      .Map("hello {person}").WithHandler((string person) => $"hello:{person}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["greet", "Alice"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("greet:Alice").ShouldBeTrue();
    terminal.OutputContains("hello:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_progressive_specificity_deploy_prod_tag_v1_0()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env} --tag {t}").WithHandler((string env, string t) => $"with-tag:{env},{t}").AsQuery().Done()
      .Map("deploy {env}").WithHandler((string env) => $"env-only:{env}").AsQuery().Done()
      .Map("deploy").WithHandler(() => "bare-deploy").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "prod", "--tag", "v1.0"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("with-tag:prod,v1.0").ShouldBeTrue();
    terminal.OutputContains("env-only:").ShouldBeFalse();
    terminal.OutputContains("bare-deploy").ShouldBeFalse();

    await Task.CompletedTask;
  }
}

}
