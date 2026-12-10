#!/usr/bin/env -S dotnet --

#region Purpose
// Pins routes mixing required options, optional options, and flags.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Options
{

[TestTag("Options")]
public class MixedRequiredOptionalTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MixedRequiredOptionalTests>();

  public static async Task Should_match_when_all_options_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod", "--version", "v1.0", "--dry-run"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:prod|ver:v1.0|dryRun:True").ShouldBeTrue();
  }

  public static async Task Should_match_with_only_required_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:prod|ver:null|dryRun:False").ShouldBeTrue();
  }

  public static async Task Should_not_match_when_missing_required_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--version", "v1.0"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_match_with_required_and_boolean_only()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "staging", "--dry-run"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:staging|ver:null|dryRun:True").ShouldBeTrue();
  }
}

}
