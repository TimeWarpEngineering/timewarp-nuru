#!/usr/bin/env -S dotnet --

#region Purpose
// Pins boolean flags, mixed required and optional options, and typed option values in route matching.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

#pragma warning disable RCS1163 // Unused parameter - expected in negative test cases

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class BooleanMixedTypedOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BooleanMixedTypedOptionTests>();

  public static async Task Should_match_boolean_flag_build_verbose_true()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_boolean_flag_build_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_mixed_required_optional_deploy_env_prod_tag_v1_0_verbose()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {e} --tag {t?} --verbose")
      .WithHandler((string e, string? t, bool verbose) => $"e:{e}|t:{t ?? "NULL"}|verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod", "--tag", "v1.0", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:prod").ShouldBeTrue();
    testTerminal.OutputContains("t:v1.0").ShouldBeTrue();
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_mixed_required_optional_deploy_env_prod_defaults()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {e} --tag? {t?} --verbose")
      .WithHandler((string e, string? t, bool verbose) => $"e:{e}|t:{t ?? "NULL"}|verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:prod").ShouldBeTrue();
    testTerminal.OutputContains("t:NULL").ShouldBeTrue();
    testTerminal.OutputContains("verbose:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_mixed_missing_required_deploy_tag_v1_0()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {e} --tag? {t?} --verbose").WithHandler((string e, string? t, bool verbose) => 0).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--tag", "v1.0"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_match_typed_option_server_port_8080()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("server --port {num:int}")
      .WithHandler((int num) => $"num:{num}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["server", "--port", "8080"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("num:8080").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_typed_option_server_port_abc()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("server --port {num:int}")
      .WithHandler((int num) => 0)
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["server", "--port", "abc"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }
}

}
