#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for #387: enum parameters in option positions (--option {enumValue}) must bind.
#endregion

#region Design
// Regression: enum option parameters (--option {enumValue}) were not converted by the source generator.
// A declared option's --name=value is a route token, not a configuration override.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
[TestTag("Enum")]
public class EnumOptionParameterTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EnumOptionParameterTests>();

  public enum Environment
  {
    Dev,
    Staging,
    Prod
  }

  public enum LogLevel
  {
    Debug,
    Info,
    Warning,
    Error
  }

  public static async Task Should_bind_enum_option_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment}")
        .WithHandler((Environment environment) => $"env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "Prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Prod").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_case_insensitive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment}")
        .WithHandler((Environment environment) => $"env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Prod").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_equals_syntax()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment}")
        .WithHandler((Environment environment) => $"env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env=staging"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Staging").ShouldBeTrue();
  }

  public static async Task Should_show_error_for_invalid_enum_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment}")
        .WithHandler((Environment environment) => $"env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "invalid"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
    testTerminal.ErrorContains("Dev").ShouldBeTrue("Should show valid values");
    testTerminal.ErrorContains("Staging").ShouldBeTrue("Should show valid values");
    testTerminal.ErrorContains("Prod").ShouldBeTrue("Should show valid values");
  }

  public static async Task Should_bind_optional_enum_option_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env? {environment?}")
        .WithHandler((Environment? environment) => $"env:{environment?.ToString() ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "Dev"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Dev").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_enum_option_when_not_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env? {environment?}")
        .WithHandler((Environment? environment) => $"env:{environment?.ToString() ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:null").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_positional_params()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {name} --env {environment}")
        .WithHandler((string name, Environment environment) => $"name:{name}|env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "myapp", "--env", "Staging"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:myapp|env:Staging").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_flag()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment} --verbose")
        .WithHandler((Environment environment, bool verbose) => $"env:{environment}|verbose:{verbose}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "Prod", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Prod|verbose:True").ShouldBeTrue();
  }

  public static async Task Should_bind_multiple_enum_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {environment} --log {logLevel}")
        .WithHandler((Environment environment, LogLevel logLevel) => $"env:{environment}|log:{logLevel}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "Staging", "--log", "Debug"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Staging|log:Debug").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env,-e {environment}")
        .WithHandler((Environment environment) => $"env:{environment}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "-e", "Dev"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:Dev").ShouldBeTrue();
  }
}

}
