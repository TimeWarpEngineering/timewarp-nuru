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
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("git push origin main");
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git push origin main")
        .WithHandler(() => "Pushed!")
        .AsCommand()
        .Done()
      .Map("{arg}")
        .WithHandler((string arg) => $"Got: {arg}")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Got: push").ShouldBeTrue("Alt+Ctrl+Y should yank first argument (index 1)");
  }

  public static async Task Should_yank_command_name_with_alt_0_alt_period()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("git push origin main");
    testTerminal.QueueKey(ConsoleKey.D0, alt: true);
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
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
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    (testTerminal.OutputContains("Git command!") || testTerminal.OutputContains("Got: git"))
      .ShouldBeTrue("Alt+0 Alt+. should yank command name (index 0)");
  }

  public static async Task Should_yank_specific_argument_with_digit_prefix()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("git push origin main");
    testTerminal.QueueKey(ConsoleKey.D3, alt: true);
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git push origin main")
        .WithHandler(() => "Pushed!")
        .AsCommand()
        .Done()
      .Map("{arg}")
        .WithHandler((string arg) => $"Got: {arg}")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Got: main").ShouldBeTrue("Alt+3 Alt+. should yank argument at index 3");
  }

  public static async Task Should_handle_single_word_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueKeys("echo ");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => "OK")
        .AsQuery()
        .Done()
      .Map("echo {arg}")
        .WithHandler((string arg) => $"Echo: {arg}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Echo: status").ShouldBeTrue("Alt+. should yank single word command as argument");
  }

  public static async Task Should_reset_cycle_after_other_key()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("greet Bob");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKeys(" ");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKeys("done");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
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
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Done!").ShouldBeTrue("Typing should reset yank-arg cycle");
  }

  public static async Task Should_insert_at_cursor_position()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet World");
    testTerminal.QueueKeys("hello ");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("hello {name}")
        .WithHandler((string name) => $"Hi, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hi, World!").ShouldBeTrue("Alt+. should insert at cursor position");
  }
}

}
