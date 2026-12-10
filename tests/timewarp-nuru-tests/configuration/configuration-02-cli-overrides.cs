#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that CLI configuration overrides (#353) work with IConfiguration and IOptions<T>: flat Key=value
// and hierarchical --Section:Key=value overrides take precedence over settings file values.
#endregion

#region Design
// The options class lives at global scope so the generator discovers it.
// A CLI override takes precedence over the same key in the settings file; keys that were not overridden keep
// the file value.
// Forward slash forms (/Key=value, /Section:Key=value) are filtered from route matching as configuration.
// Space-separated options (--key value) are route options and are not filtered; only --key=value is config.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public class TestConfigOptions
{
  public string Value { get; set; } = "default";
  public int Number { get; set; }
}

namespace TimeWarp.Nuru.Tests.Configuration
{
  [TestTag("Configuration")]
  [TestTag("CliOverrides")]
  public class CliOverrideTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<CliOverrideTests>();

    public static async Task Should_override_flat_key_from_cli()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-flat", "--FlatKey=overridden"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-flat")
          .WithHandler((IConfiguration config) =>
            $"FlatKey: {config["FlatKey"] ?? "(not set)"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("FlatKey: overridden").ShouldBeTrue();
    }

    public static async Task Should_override_hierarchical_key_from_cli()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = [
        "cfg02-hierarchical",
        "--TestConfig:Value=cli-override",
        "--TestConfig:Number=42"
      ];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-hierarchical")
          .WithHandler((IOptions<TestConfigOptions> opts) =>
            $"Value: {opts.Value.Value}, Number: {opts.Value.Number}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Value: cli-override").ShouldBeTrue();
      testTerminal.OutputContains("Number: 42").ShouldBeTrue();
    }

    public static async Task Should_inject_configuration_with_cli_overrides()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = [
        "cfg02-precedence",
        "--TestConfig:Value=cli-wins"
      ];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-precedence")
          .WithHandler((IOptions<TestConfigOptions> opts, IConfiguration config) =>
          {
            string optionsValue = opts.Value.Value;
            string configValue = config["TestConfig:Value"] ?? "(not set)";
            int optionsNumber = opts.Value.Number;
            return $"IOptions: {optionsValue}, IConfig: {configValue}, Number: {optionsNumber}";
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("IOptions: cli-wins").ShouldBeTrue();
      testTerminal.OutputContains("IConfig: cli-wins").ShouldBeTrue();
    }

    public static async Task Should_use_defaults_when_no_cli_override()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-defaults"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-defaults")
          .WithHandler((IOptions<TestConfigOptions> opts) =>
            $"Value: {opts.Value.Value}, Number: {opts.Value.Number}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Value: default").ShouldBeTrue();
      testTerminal.OutputContains("Number: 0").ShouldBeTrue();
    }

    public static async Task Should_override_with_forward_slash_format()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-slash", "/SlashKey=slash-value"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-slash")
          .WithHandler((IConfiguration config) =>
            $"SlashKey: {config["SlashKey"] ?? "(not set)"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("SlashKey: slash-value").ShouldBeTrue();
    }

    public static async Task Should_override_with_forward_slash_hierarchical()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-slash-hier", "/TestConfig:Value=slash-hier"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-slash-hier")
          .WithHandler((IOptions<TestConfigOptions> opts) =>
            $"Value: {opts.Value.Value}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Value: slash-hier").ShouldBeTrue();
    }

    public static async Task Should_not_filter_space_separated_option()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-option", "--output", "myfile.txt"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-option --output {file}")
          .WithHandler((string file) => $"Output: {file}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Output: myfile.txt").ShouldBeTrue();
    }
  }
}
