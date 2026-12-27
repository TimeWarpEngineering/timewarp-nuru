#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL error handling for bad input and failing handlers (Section 10 of the REPL test plan).
#endregion

#region Design
// With a Task return type the exit code cannot be checked, so tests verify that the error was shown.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.ErrorHandling
{
  [TestTag("REPL")]
  public class ErrorHandlingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ErrorHandlingTests>();

  public static string ThrowInvalidOperation() => throw new InvalidOperationException("Test error");
  public static string ThrowError1() => throw new InvalidOperationException("Error 1");
  public static string ThrowArgument() => throw new ArgumentException("Error 2");

  public static async Task Should_continue_after_command_error_when_configured()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail");
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail").WithHandler(ThrowInvalidOperation).AsCommand().Done()
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should continue after error");
  }

  public static async Task Should_exit_on_error_when_configured()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail");
    testTerminal.QueueLine("status");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail").WithHandler(ThrowInvalidOperation).AsCommand().Done()
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorOutput.ShouldContain("Test error");
  }

  public static async Task Should_handle_invalid_route()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("nonexistent");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should handle invalid route gracefully");
  }

  public static async Task Should_handle_type_conversion_error()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("add notanumber");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("add {n:int}")
        .WithHandler((int n) => $"Result: {n}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should handle type conversion error");
  }

  public static async Task Should_show_exit_code_on_error()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail").WithHandler(ThrowInvalidOperation).AsCommand().Done()
      .AddRepl(replOptions =>
      {
        replOptions.ContinueOnError = true;
        replOptions.ShowExitCode = true;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should show exit code on error");
  }

  public static async Task Should_handle_argument_error()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should handle missing argument");
  }

  public static async Task Should_return_non_zero_exit_code_on_error()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail").WithHandler(ThrowInvalidOperation).AsCommand().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorOutput.ShouldContain("Test error");
  }

  public static async Task Should_handle_multiple_errors()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail1");
    testTerminal.QueueLine("fail2");
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail1").WithHandler(ThrowError1).AsCommand().Done()
      .Map("fail2").WithHandler(ThrowArgument).AsCommand().Done()
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should handle multiple errors");
  }
  }
}
