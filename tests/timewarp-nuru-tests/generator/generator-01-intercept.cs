#!/usr/bin/env -S dotnet --

#region Purpose
// Minimal end-to-end tests of the source generator interceptor (generator phase 6).
#endregion

#region Design
// Route specificity: a literal route (deploy prod) wins over a parameterized one (deploy {env}).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Minimal
{
  [TestTag("Generator")]
  public class MinimalInterceptTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MinimalInterceptTests>();

    public static async Task Should_intercept_single_route()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("ping")
          .WithHandler(() => "pong")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["ping"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("pong").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_return_error_for_unknown_command()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("ping")
          .WithHandler(() => "pong")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["unknown"]);

      exitCode.ShouldBe(1);

      await Task.CompletedTask;
    }

    public static async Task Should_match_correct_route_among_multiple()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("ping")
          .WithHandler(() => "pong")
          .AsQuery()
          .Done()
        .Map("status")
          .WithHandler(() => "healthy")
          .AsQuery()
          .Done()
        .Map("version")
          .WithHandler(() => "1.0.0")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["status"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("healthy").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_handle_version_flag()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("ping")
          .WithHandler(() => "pong")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["--version"]);

      exitCode.ShouldBe(0);

      await Task.CompletedTask;
    }

    public static async Task Should_bind_string_parameter()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, World!").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_typed_int_parameter()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("repeat {count:int}")
          .WithHandler((int count) => $"Count: {count}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["repeat", "42"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Count: 42").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_multiple_parameters()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("add {a:int} {b:int}")
          .WithHandler((int a, int b) => $"Sum: {a + b}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["add", "10", "32"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Sum: 42").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_more_specific_route_first()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env}")
          .WithHandler((string env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .Map("deploy prod")
          .WithHandler(() => "Deploying to PRODUCTION with extra safety checks")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("PRODUCTION").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_fallback_to_parameterized_route()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy prod")
          .WithHandler(() => "Deploying to PRODUCTION")
          .AsCommand()
          .Done()
        .Map("deploy {env}")
          .WithHandler((string env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "staging"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Deploying to staging").ShouldBeTrue();

      await Task.CompletedTask;
    }
  }

}
