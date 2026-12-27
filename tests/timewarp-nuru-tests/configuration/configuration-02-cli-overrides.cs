#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that CLI configuration overrides (#353) work with IConfiguration and IOptions<T>: hierarchical
// --Section:Key=value overrides take precedence over settings file values.
#endregion

#region Design
// The options class lives at global scope so the generator discovers it.
// A CLI override takes precedence over the same key in the settings file; keys that were not overridden keep
// the file value.
// Forward slash forms (/Key=value, /Section:Key=value) are paths.
// Space-separated options (--key value) are route options and are not filtered; only --Section:Key=value is configuration.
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

    public static async Task Should_reject_undeclared_flat_option()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["cfg02-flat", "--FlatKey=overridden"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-flat")
          .WithHandler((IConfiguration configuration) =>
            $"FlatKey: {configuration["FlatKey"] ?? "(not set)"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(1);
      testTerminal.OutputContains("FlatKey:").ShouldBeFalse();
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
          .WithHandler((IOptions<TestConfigOptions> options) =>
            $"Value: {options.Value.Value}, Number: {options.Value.Number}")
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
          .WithHandler((IOptions<TestConfigOptions> options, IConfiguration configuration) =>
          {
            string optionsValue = options.Value.Value;
            string configValue = configuration["TestConfig:Value"] ?? "(not set)";
            int optionsNumber = options.Value.Number;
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
          .WithHandler((IOptions<TestConfigOptions> options) =>
            $"Value: {options.Value.Value}, Number: {options.Value.Number}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Value: default").ShouldBeTrue();
      testTerminal.OutputContains("Number: 0").ShouldBeTrue();
    }

    public static async Task Should_preserve_forward_slash_arguments_as_paths()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("cfg02-slash {path}")
          .WithHandler((string path) => $"path:{path}")
          .AsQuery()
          .Done()
        .Build();

      foreach (string path in new[] { "/SlashKey=slash-value", "/TestConfig:Value=slash-hier" })
      {
        testTerminal.Clear();
        int exitCode = await nuruApp.RunAsync(["cfg02-slash", path]);
        exitCode.ShouldBe(0);
        testTerminal.OutputContains($"path:{path}").ShouldBeTrue();
      }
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
