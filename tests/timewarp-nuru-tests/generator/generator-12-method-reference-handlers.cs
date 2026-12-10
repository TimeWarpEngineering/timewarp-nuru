#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that .WithHandler(MethodName) works with method references, not just lambdas.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.MethodReference
{
  [TestTag("Generator")]
  public class MethodReferenceHandlerTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MethodReferenceHandlerTests>();

    public static async Task Should_invoke_method_reference_handler()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("greet {name}")
          .WithHandler(Greet)
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, World!").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_invoke_parameterless_method_reference()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("version")
          .WithHandler(GetVersion)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["version"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("1.0.0").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_invoke_static_class_method_reference()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env}")
          .WithHandler(Handlers.Deploy)
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "production"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Deploying to production").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_inject_terminal_into_method_reference()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("status")
          .WithHandler(PrintStatus)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["status"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Status: OK").ShouldBeTrue();

      await Task.CompletedTask;
    }

    internal static void Greet(string name, ITerminal terminal)
      => terminal.WriteLine($"Hello, {name}!");

    internal static string GetVersion()
      => "1.0.0";

    internal static void PrintStatus(ITerminal terminal)
      => terminal.WriteLine("Status: OK");
  }

  internal static class Handlers
  {
    internal static void Deploy(string env, ITerminal terminal)
      => terminal.WriteLine($"Deploying to {env}...");
  }
}
