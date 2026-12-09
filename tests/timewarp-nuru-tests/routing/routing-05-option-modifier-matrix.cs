#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the required and optional flag and value combinations of the option-matching matrix.
#endregion

#region Design
// Required flag with optional value (--config {mode?}): the flag present without a value binds null; a missing
// flag does not match.
// Optional flag with optional value (--config? {mode?}): flag present without a value, and flag omitted
// entirely, both match.
// Optional flag with required value (--config? {mode}): flag omitted matches; flag present without its value
// does not match.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

#pragma warning disable RCS1163 // Unused parameter - expected in negative test cases

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class OptionModifierMatrixTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionModifierMatrixTests>();

  public static async Task Should_match_required_option_build_config_debug()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config {mode}")
      .WithHandler((string mode) => $"mode:{mode}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config", "debug"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:debug").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_missing_required_option_build()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config {mode}")
      .WithHandler((string mode) => 0)
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_match_required_flag_optional_value_build_config_release()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config", "release"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:release").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_required_flag_optional_value_build_config_no_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_required_flag_optional_value_build_missing_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config {mode?}")
      .WithHandler((string? mode) => 0)
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_optional_value_build_config_release()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config", "release"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:release").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_optional_value_build_config_no_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_optional_value_build_missing_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_required_value_build_config_debug()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config", "debug"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:debug").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_optional_flag_required_value_build_missing_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode}")
      .WithHandler((string? mode) => $"mode:{mode ?? "NULL"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:NULL").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_optional_flag_required_value_build_config_no_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode}")
      .WithHandler((string? mode) => 0)
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }
}

}
