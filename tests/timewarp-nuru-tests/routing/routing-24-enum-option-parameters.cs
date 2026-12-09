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
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((Environment env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Prod").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_case_insensitive()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((Environment env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Prod").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_equals_syntax()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((Environment env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env=staging"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Staging").ShouldBeTrue();
  }

  public static async Task Should_show_error_for_invalid_enum_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((Environment env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "invalid"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Error").ShouldBeTrue();
    terminal.ErrorContains("Dev").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Staging").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Prod").ShouldBeTrue("Should show valid values");
  }

  public static async Task Should_bind_optional_enum_option_when_provided()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env? {env?}")
        .WithHandler((Environment? env) => $"env:{env?.ToString() ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Dev"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Dev").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_enum_option_when_not_provided()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env? {env?}")
        .WithHandler((Environment? env) => $"env:{env?.ToString() ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:null").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_positional_params()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {name} --env {env}")
        .WithHandler((string name, Environment env) => $"name:{name}|env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "myapp", "--env", "Staging"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("name:myapp|env:Staging").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --verbose")
        .WithHandler((Environment env, bool verbose) => $"env:{env}|verbose:{verbose}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Prod", "--verbose"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Prod|verbose:True").ShouldBeTrue();
  }

  public static async Task Should_bind_multiple_enum_options()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env} --log {level}")
        .WithHandler((Environment env, LogLevel level) => $"env:{env}|log:{level}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Staging", "--log", "Debug"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Staging|log:Debug").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_option_with_short_form()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env,-e {env}")
        .WithHandler((Environment env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "-e", "Dev"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("env:Dev").ShouldBeTrue();
  }
}

}
