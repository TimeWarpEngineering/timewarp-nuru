#!/usr/bin/env -S dotnet --

#region Purpose
// Pins long and short option aliases, including optional flags and optional values.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

#pragma warning disable RCS1163 // Unused parameter - expected in negative test cases

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class OptionAliasMatchingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionAliasMatchingTests>();

  public static async Task Should_match_option_alias_build_verbose()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_option_alias_build_v()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-v"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_boolean_long_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v?")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_boolean_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v?")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-v"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_boolean_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v?")
      .WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_value_long_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --output,-o? {file}")
      .WithHandler((string source, string? file) => $"source:{source}|file:{file ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "/data", "--output", "result.tar"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("file:result.tar").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_value_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --output,-o? {file}")
      .WithHandler((string source, string? file) => $"source:{source}|file:{file ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "/data", "-o", "result.tar"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("file:result.tar").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_value_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --output,-o? {file}")
      .WithHandler((string source, string? file) => $"source:{source}|file:{file ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "/data"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("file:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_optional_value_long_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --config,-c? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--config", "debug"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:debug").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_optional_value_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --config,-c? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-c", "release"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:release").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_optional_value_flag_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --config,-c? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_optional_value_value_omitted_long()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --config,-c? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_with_alias_and_optional_value_value_omitted_short()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --config,-c? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-c"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
