#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the built-in REPL commands such as help, history and exit (Section 9 of the REPL test plan).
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
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Exit command should terminate session");
  }

  public static async Task Should_handle_quit_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("quit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Quit command should terminate session");
  }

  public static async Task Should_handle_q_shortcut()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("q");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("q shortcut should terminate session");
  }

  public static async Task Should_handle_help_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("help");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Help command should work");
  }

  public static async Task Should_handle_clear_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("clear");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("[CLEAR]")
      .ShouldBeTrue("Clear command should clear screen");
  }

  public static async Task Should_handle_cls_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("cls");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("[CLEAR]")
      .ShouldBeTrue("cls command should clear screen");
  }

  public static async Task Should_handle_history_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("History command should work");
  }

  public static async Task Should_handle_clear_history_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("clear-history");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Clear-history command should work");
  }
  }
}
