#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins YankNthArg integration and yank-argument edge cases for the REPL; split from repl-33-yank-arguments.cs.
#endregion

#region Design
// Alt+Ctrl+Y yanks the first argument (index 1). Alt+digit then Alt+. yanks the argument at that index,
// where index 0 is the command name. Typing a character breaks the Alt+. cycle, so the next Alt+. starts
// again from the most recent entry.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.YankArgumentsNthAndEdge
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("YankArg")]
public class YankArgumentNthAndEdgeTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<YankArgumentNthAndEdgeTests>();

  public static async Task Should_yank_first_argument_with_alt_ctrl_y()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("git push origin main");
    terminal.QueueKey(ConsoleKey.Y, ctrl: true, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git push origin main")
        .WithHandler(() => "Pushed!")
        .AsCommand()
        .Done()
      .Map("{arg}")
        .WithHandler((string arg) => $"Got: {arg}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Got: push").ShouldBeTrue("Alt+Ctrl+Y should yank first argument (index 1)");
  }

  public static async Task Should_yank_command_name_with_alt_0_alt_period()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("git push origin main");
    terminal.QueueKey(ConsoleKey.D0, alt: true);
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git push origin main")
        .WithHandler(() => "Pushed!")
        .AsCommand()
        .Done()
      .Map("git")
        .WithHandler(() => "Git command!")
        .AsQuery()
        .Done()
      .Map("{arg}")
        .WithHandler((string arg) => $"Got: {arg}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    (terminal.OutputContains("Git command!") || terminal.OutputContains("Got: git"))
      .ShouldBeTrue("Alt+0 Alt+. should yank command name (index 0)");
  }

  public static async Task Should_yank_specific_argument_with_digit_prefix()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("git push origin main");
    terminal.QueueKey(ConsoleKey.D3, alt: true);
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git push origin main")
        .WithHandler(() => "Pushed!")
        .AsCommand()
        .Done()
      .Map("{arg}")
        .WithHandler((string arg) => $"Got: {arg}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Got: main").ShouldBeTrue("Alt+3 Alt+. should yank argument at index 3");
  }

  public static async Task Should_handle_single_word_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueKeys("echo ");
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status")
        .WithHandler(() => "OK")
        .AsQuery()
        .Done()
      .Map("echo {arg}")
        .WithHandler((string arg) => $"Echo: {arg}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Echo: status").ShouldBeTrue("Alt+. should yank single word command as argument");
  }

  public static async Task Should_reset_cycle_after_other_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("greet Bob");
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKeys(" ");
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKeys("done");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("done")
        .WithHandler(() => "Done!")
        .AsQuery()
        .Done()
      .Map("{text}")
        .WithHandler((string text) => $"Got: {text}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Done!").ShouldBeTrue("Typing should reset yank-arg cycle");
  }

  public static async Task Should_insert_at_cursor_position()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet World");
    terminal.QueueKeys("hello ");
    terminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("hello {name}")
        .WithHandler((string name) => $"Hi, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Hi, World!").ShouldBeTrue("Alt+. should insert at cursor position");
  }
}

}
