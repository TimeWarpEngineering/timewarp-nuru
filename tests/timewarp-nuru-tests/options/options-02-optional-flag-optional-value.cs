#!/usr/bin/env -S dotnet --

#region Purpose
// Pins routes with an optional flag that takes an optional value (--flag? {value?}).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Options
{

[TestTag("Options")]
public class OptionalFlagOptionalValueTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionalFlagOptionalValueTests>();

  public static async Task Should_match_without_optional_flag()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
        .WithHandler((string? mode) => $"mode:{mode ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["build"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:null").ShouldBeTrue();
  }

  public static async Task Should_match_with_flag_and_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
        .WithHandler((string? mode) => $"mode:{mode ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config", "debug"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:debug").ShouldBeTrue();
  }

  public static async Task Should_match_with_flag_but_no_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --config? {mode?}")
        .WithHandler((string? mode) => $"mode:{mode ?? "null"}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--config"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("mode:null").ShouldBeTrue();
  }
}

}
