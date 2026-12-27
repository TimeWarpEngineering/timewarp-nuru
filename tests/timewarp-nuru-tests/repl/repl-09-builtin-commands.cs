#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the built-in REPL commands such as history and exit, plus generated --help (Section 9 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.BuiltinCommands
{
  [TestTag("REPL")]
  public class BuiltinCommandsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<BuiltinCommandsTests>();

  public static async Task Should_handle_exit_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Exit command should terminate session");
  }

  public static async Task Should_handle_quit_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("quit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Quit command should terminate session");
  }

  public static async Task Should_handle_q_shortcut()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("q");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("q shortcut should terminate session");
  }

  public static async Task Should_handle_help_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("--help");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("status")
      .ShouldBeTrue("The --help hint should list the registered status command");
    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should exit cleanly after help");
  }

  public static async Task Should_handle_clear_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("clear");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("[CLEAR]")
      .ShouldBeTrue("Clear command should clear screen");
  }

  public static async Task Should_handle_cls_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("cls");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("[CLEAR]")
      .ShouldBeTrue("cls command should clear screen");
  }

  public static async Task Should_handle_history_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("History command should work");
  }

  public static async Task Should_handle_clear_history_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("clear-history");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Clear-history command should work");
  }
  }
}
