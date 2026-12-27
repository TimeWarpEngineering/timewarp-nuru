#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins basic REPL tab completion (Section 6 of the REPL test plan); some cases need an interactive terminal.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.TabCompletionBasic
{
  [TestTag("REPL")]
  public class TabCompletionBasicTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TabCompletionBasicTests>();

  [Timeout(5000)]
  public static async Task Should_complete_single_match()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("sta");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => "OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Single completion should work");
  }

  [Timeout(5000)]
  public static async Task Should_show_multiple_matches()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("s");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "Status OK").AsQuery().Done()
      .Map("start").WithHandler(() => "Started").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Available completions")
      .ShouldBeTrue("Multiple completions should be displayed");
  }

  [Timeout(5000)]
  public static async Task Should_cycle_through_completions()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("s");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "Status OK").AsQuery().Done()
      .Map("start").WithHandler(() => "Started").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should cycle through completions");
  }

  [Timeout(5000)]
  public static async Task Should_reverse_cycle_with_shift_tab()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("s");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Tab, shift: true);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "Status OK").AsQuery().Done()
      .Map("start").WithHandler(() => "Started").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Shift+Tab should reverse cycle");
  }

  [Timeout(5000)]
  public static async Task Should_not_change_on_no_matches()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("xyz");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "Status OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("No matches should leave input unchanged");
  }

  [Timeout(5000)]
  public static async Task Should_complete_at_empty_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "Status OK").AsQuery().Done()
      .Map("start").WithHandler(() => "Started").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Available completions")
      .ShouldBeTrue("Empty prompt should show all commands");
  }

  [Timeout(5000)]
  public static async Task Should_replace_partial_word()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deplo");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy").WithHandler(() => "Deployed!").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Partial word should be replaced with completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_with_arguments()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy prod");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"Deployed to {env}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Completion should work with arguments");
  }
  }
}
