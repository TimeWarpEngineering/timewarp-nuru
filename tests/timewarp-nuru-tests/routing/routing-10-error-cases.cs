#!/usr/bin/env -S dotnet --

#region Purpose
// Pins routing error cases: unmatched input, missing values and invalid arguments.
#endregion

#region Design
// Duplicate boolean flags are allowed (common in CLIs); the first match wins.
// An option the route does not declare fails the call and the handler does not run.
// Two-pass processing lets options appear anywhere, before or between positional arguments.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class ErrorCasesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ErrorCasesTests>();

  public static async Task Should_no_matching_route_unknown()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("status").WithHandler(() => { }).AsQuery().Done()
      .Map("version").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["unknown"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_type_conversion_failure_delay_abc()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("delay {ms:int}").WithHandler((int ms) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["delay", "abc"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_missing_required_option_value_build_config()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("build --config {mode}").WithHandler((string mode) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_allow_duplicate_boolean_flag_build_verbose_verbose()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("build --verbose").WithHandler((bool verbose) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["build", "--verbose", "--verbose"]);

    exitCode.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_fail_with_unknown_option()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("build --verbose").WithHandler((bool verbose) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["build", "--verbose", "--unknown"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_mixed_positionals_with_options_deploy_prod_tag_v1_0()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("deploy {env} --tag {t}").WithHandler((string env, string t) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "--tag", "v1.0"]);

    exitCode.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_match_options_before_positionals()
  {
#pragma warning disable RCS1163 // Unused parameter
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("deploy {env} --tag {t}").WithHandler((string env, string t) => 0).AsCommand().Done()
      .Build();
#pragma warning restore RCS1163 // Unused parameter

    int exitCode = await nuruApp.RunAsync(["deploy", "--tag", "v1.0", "prod"]);

    exitCode.ShouldBe(0);

    await Task.CompletedTask;
  }
}

}
