#!/usr/bin/env -S dotnet --

#region Purpose
// Pins how the configuration-override filter treats option tokens (task 591-001): a declared long
// option's --name=value and --name:value bind, a declared flag's --flag=value is an error, and every
// token after "--" reaches the route as typed and never becomes configuration.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class OptionEqualsAndEndOfOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionEqualsAndEndOfOptionsTests>();

  public static async Task Should_bind_declared_option_with_equals_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("report --format {format}").WithHandler((string format) => $"format:{format}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["report", "--format=json"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("format:json").ShouldBeTrue();
  }

  public static async Task Should_bind_declared_option_with_colon_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("report --format {format}").WithHandler((string format) => $"format:{format}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["report", "--format:json"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("format:json").ShouldBeTrue();
  }

  public static async Task Should_keep_value_text_after_the_first_separator()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("connect --connection {conn}").WithHandler((string conn) => $"conn:{conn}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["connect", "--connection=Server=localhost:5432;Database=mydb"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("conn:Server=localhost:5432;Database=mydb").ShouldBeTrue();
  }

  public static async Task Should_reject_declared_flag_with_equals_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose").WithHandler((bool verbose) => $"build:{verbose}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbose=true"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--verbose=true'").ShouldBeTrue();
    testTerminal.OutputContains("build:").ShouldBeFalse();
  }

  public static async Task Should_still_filter_undeclared_configuration_override()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("report --format {format}").WithHandler((string format) => $"format:{format}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["report", "--format=json", "--Logging:LogLevel:Default=Debug"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("format:json").ShouldBeTrue();
  }

  public static async Task Should_forward_every_token_after_end_of_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run {target} {*args}")
        .WithHandler((string target, string[] args) => $"run:{target}|{string.Join(",", args)}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "build", "--", "--foo=bar", "/p:X=Y", "--Section:Key=v", "/usr/bin"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("run:build|--foo=bar,/p:X=Y,--Section:Key=v,/usr/bin").ShouldBeTrue();
  }

  public static async Task Should_not_bind_declared_option_after_end_of_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("exec --format? {format?} {*args}")
        .WithHandler((string? format, string[] args) => $"exec:{format ?? "none"}|{string.Join(",", args)}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["exec", "--", "--format:json", "--format=xml"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("exec:none|--format:json,--format=xml").ShouldBeTrue();
  }

  public static async Task Should_not_read_tokens_after_end_of_options_as_configuration()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("pass {*args}")
        .WithHandler((string[] args, IConfiguration configuration) =>
          $"pass:{string.Join(",", args)}|before:{configuration["Test:Before"] ?? "unset"}|after:{configuration["Test:After"] ?? "unset"}")
        .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["pass", "--Test:Before=yes", "--", "--Test:After=yes"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("pass:--Test:After=yes|before:yes|after:unset").ShouldBeTrue();
  }

  public static async Task Should_keep_override_after_declared_colon_option_with_configuration()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("report --format {format}")
        .WithHandler((string format, IConfiguration configuration) =>
          $"format:{format}|host:{configuration["Database:Host"] ?? "unset"}|key:{configuration["format:json"] ?? "unset"}")
        .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["report", "--format:json", "--Database:Host=prod"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("format:json|host:prod|key:unset").ShouldBeTrue();
  }
}

}
