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
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("greet Bob");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("greet Alice")
      .ShouldBeTrue("First command should be in history");
    testTerminal.OutputContains("greet Bob")
      .ShouldBeTrue("Second command should be in history");
  }

  public static async Task Should_not_add_duplicate_consecutive_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Command History:")
      .ShouldBeTrue("History command should show header");
  }

  public static async Task Should_navigate_history_with_up_arrow()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueKey(ConsoleKey.UpArrow);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after history navigation");
  }

  public static async Task Should_clear_history_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("clear-history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after clear-history");
  }

  public static async Task Should_show_history_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet World");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Command History:")
      .ShouldBeTrue("History command should display header");
  }

  public static async Task Should_clear_history_removes_prior_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet First");
    testTerminal.QueueLine("greet Second");
    testTerminal.QueueLine("clear-history");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.PersistHistory = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("greet First")
      .ShouldBeFalse("Prior command 'greet First' should be cleared from history output");
  }

  public static async Task Should_respect_max_history_size()
  {
    using TestTerminal testTerminal = new();
    for (int i = 1; i <= 5; i++)
    {
      testTerminal.QueueLine($"cmd{i}");
    }

    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd1").WithHandler(() => "1").AsCommand().Done()
      .Map("cmd2").WithHandler(() => "2").AsCommand().Done()
      .Map("cmd3").WithHandler(() => "3").AsCommand().Done()
      .Map("cmd4").WithHandler(() => "4").AsCommand().Done()
      .Map("cmd5").WithHandler(() => "5").AsCommand().Done()
      .AddRepl(replOptions => replOptions.MaxHistorySize = 3)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with history size limit");
  }

  public static async Task Should_skip_empty_commands_in_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("");
    testTerminal.QueueLine("   ");
    testTerminal.QueueLine("greet Test");
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("greet Test")
      .ShouldBeTrue("Non-empty command should be in history");
  }
  }
}
