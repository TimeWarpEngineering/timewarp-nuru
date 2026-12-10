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
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git status").WithHandler(() => "literal:git-status").AsQuery().Done()
      .Map("git {command}").WithHandler((string command) => $"param:{command}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "status"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("literal:git-status").ShouldBeTrue();
    testTerminal.OutputContains("param:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_typed_parameter_delay_500()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("delay {ms:int}").WithHandler((int ms) => $"typed:{ms}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["delay", "500"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("typed:500").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_use_explicit_subcommands_for_different_types()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("delay-ms {ms:int}").WithHandler((int ms) => $"typed:{ms}").AsQuery().Done()
      .Map("delay-duration {duration}").WithHandler((string duration) => $"untyped:{duration}").AsQuery().Done()
      .Build();

    int exitCode1 = await nuruApp.RunAsync(["delay-ms", "500"]);
    exitCode1.ShouldBe(0);
    testTerminal.OutputContains("typed:500").ShouldBeTrue();

    testTerminal.ClearOutput();
    int exitCode2 = await nuruApp.RunAsync(["delay-duration", "5s"]);
    exitCode2.ShouldBe(0);
    testTerminal.OutputContains("untyped:5s").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_select_required_over_optional_deploy_prod()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}").WithHandler((string env) => $"required:{env}").AsQuery().Done()
      .Map("deploy {env?}").WithHandler((string? env) => $"optional:{env}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("required:prod").ShouldBeTrue();
    testTerminal.OutputContains("optional:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_no_option_over_required_option_build()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build").WithHandler(() => "no-option:build").AsQuery().Done()
      .Map("build --config {m}").WithHandler((string m) => $"required-option:config={m}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("no-option:build").ShouldBeTrue();
    testTerminal.OutputContains("required-option:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_catch_all_fallback_git_push()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git status").WithHandler(() => "literal:git-status").AsQuery().Done()
      .Map("git commit").WithHandler(() => "literal:git-commit").AsQuery().Done()
      .Map("git {*args}").WithHandler((string[] args) => $"catchall:{string.Join(",", args)}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "push"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("literal:").ShouldBeFalse();
    testTerminal.OutputContains("catchall:push").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_select_first_registered_on_equal_specificity_greet_Alice()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}").WithHandler((string name) => $"greet:{name}").AsQuery().Done()
      .Map("hello {person}").WithHandler((string person) => $"hello:{person}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet", "Alice"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("greet:Alice").ShouldBeTrue();
    testTerminal.OutputContains("hello:").ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_select_progressive_specificity_deploy_prod_tag_v1_0()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --tag {t}").WithHandler((string env, string t) => $"with-tag:{env},{t}").AsQuery().Done()
      .Map("deploy {env}").WithHandler((string env) => $"env-only:{env}").AsQuery().Done()
      .Map("deploy").WithHandler(() => "bare-deploy").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "--tag", "v1.0"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("with-tag:prod,v1.0").ShouldBeTrue();
    testTerminal.OutputContains("env-only:").ShouldBeFalse();
    testTerminal.OutputContains("bare-deploy").ShouldBeFalse();

    await Task.CompletedTask;
  }
}

}
