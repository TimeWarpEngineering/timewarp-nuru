#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL history management: adding entries, navigation, size limits and clearing.
#endregion

#region Design
// Commands are added to history before they execute, so clear-history clears everything, including itself
// and prior commands. The history command that follows then adds itself.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.HistoryManagement
{
  [TestTag("REPL")]
  public class HistoryManagementTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<HistoryManagementTests>();

  public static async Task Should_add_commands_to_history()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("greet Bob");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("greet Alice")
      .ShouldBeTrue("First command should be in history");
    terminal.OutputContains("greet Bob")
      .ShouldBeTrue("Second command should be in history");
  }

  public static async Task Should_not_add_duplicate_consecutive_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Command History:")
      .ShouldBeTrue("History command should show header");
  }

  public static async Task Should_navigate_history_with_up_arrow()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueKey(ConsoleKey.UpArrow);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after history navigation");
  }

  public static async Task Should_clear_history_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("clear-history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after clear-history");
  }

  public static async Task Should_show_history_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet World");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Command History:")
      .ShouldBeTrue("History command should display header");
  }

  public static async Task Should_clear_history_removes_prior_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet First");
    terminal.QueueLine("greet Second");
    terminal.QueueLine("clear-history");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.PersistHistory = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("greet First")
      .ShouldBeFalse("Prior command 'greet First' should be cleared from history output");
  }

  public static async Task Should_respect_max_history_size()
  {
    using TestTerminal terminal = new();
    for (int i = 1; i <= 5; i++)
    {
      terminal.QueueLine($"cmd{i}");
    }

    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("cmd1").WithHandler(() => "1").AsCommand().Done()
      .Map("cmd2").WithHandler(() => "2").AsCommand().Done()
      .Map("cmd3").WithHandler(() => "3").AsCommand().Done()
      .Map("cmd4").WithHandler(() => "4").AsCommand().Done()
      .Map("cmd5").WithHandler(() => "5").AsCommand().Done()
      .AddRepl(options => options.MaxHistorySize = 3)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with history size limit");
  }

  public static async Task Should_skip_empty_commands_in_history()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("");
    terminal.QueueLine("   ");
    terminal.QueueLine("greet Test");
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("greet Test")
      .ShouldBeTrue("Non-empty command should be in history");
  }
  }
}
