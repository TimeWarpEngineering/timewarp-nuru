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
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "prod", "--version", "v1.0", "--dry-run"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:prod|ver:v1.0|dryRun:True").ShouldBeTrue();
  }

  public static async Task Should_match_with_only_required_option()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:prod|ver:null|dryRun:False").ShouldBeTrue();
  }

  public static async Task Should_not_match_when_missing_required_option()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--version", "v1.0"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_match_with_required_and_boolean_only()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --version? {ver?} --dry-run")
        .WithHandler((string env, string? ver, bool dryRun) => $"env:{env}|ver:{ver ?? "null"}|dryRun:{dryRun}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "staging", "--dry-run"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:staging|ver:null|dryRun:True").ShouldBeTrue();
  }
}

}
