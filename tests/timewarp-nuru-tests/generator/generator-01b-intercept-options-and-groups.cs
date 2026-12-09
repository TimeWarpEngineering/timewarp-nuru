#!/usr/bin/env -S dotnet --

#region Purpose
// Minimal end-to-end tests of the source generator interceptor (generator phase 6): option parsing and route groups.
#endregion

#region Design
// Tests use unique command prefixes to avoid route conflicts between tests.
// Nested groups accumulate prefixes, and an outer group route keeps working after a nested group is defined.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.MinimalOptions
{
  [TestTag("Generator")]
  public class MinimalInterceptOptionsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MinimalInterceptOptionsTests>();

    public static async Task Should_parse_boolean_flag_option()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("opt-build --verbose")
          .WithHandler((bool verbose) => verbose ? "Building with verbose output" : "Building quietly")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["opt-build", "--verbose"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("verbose output").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_parse_flag_with_alias()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("opt-push {env} --force,-f")
          .WithHandler((string env, bool force) => force ? $"Force pushing to {env}" : $"Safe push to {env}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["opt-push", "prod", "-f"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Force pushing to prod").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_parse_option_with_value()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("opt-make --config {mode}")
          .WithHandler((string mode) => $"Making in {mode} mode")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["opt-make", "--config", "release"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Making in release mode").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_parse_option_with_alias_and_value()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("opt-compile --output,-o {file}")
          .WithHandler((string file) => $"Output to {file}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["opt-compile", "-o", "out.dll"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Output to out.dll").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_parse_multiple_options()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("multi-opt {env} --verbose --force --config {mode}")
          .WithHandler((string env, bool verbose, bool force, string mode) =>
            $"Multi-opt to {env}: verbose={verbose}, force={force}, mode={mode}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["multi-opt", "prod", "--verbose", "--force", "--config", "release"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Multi-opt to prod: verbose=True, force=True, mode=release").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_grouped_route()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .WithGroupPrefix("grp-admin")
          .Map("status")
            .WithHandler(() => "admin status ok")
            .AsQuery()
            .Done()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["grp-admin", "status"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("admin status ok").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_nested_group_route()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .WithGroupPrefix("grp-admin")
          .Map("restart")
            .WithHandler(() => "restarting...")
            .AsCommand()
            .Done()
          .WithGroupPrefix("config")
            .Map("get {key}")
              .WithHandler((string key) => $"config value: {key}")
              .AsQuery()
              .Done()
            .Done()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["grp-admin", "config", "get", "debug"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("config value: debug").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_outer_group_route_after_nested_group()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .WithGroupPrefix("grp-admin")
          .WithGroupPrefix("config")
            .Map("list")
              .WithHandler(() => "config list")
              .AsQuery()
              .Done()
            .Done()
          .Map("status")
            .WithHandler(() => "admin status")
            .AsQuery()
            .Done()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["grp-admin", "status"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("admin status").ShouldBeTrue();

      await Task.CompletedTask;
    }
  }

}
