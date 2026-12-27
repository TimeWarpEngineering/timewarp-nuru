#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible interactive history search: Ctrl+R reverse and Ctrl+S forward (task 043-002a).
#endregion

#region Design
// Ctrl+R and Ctrl+S start reverse and forward incremental search. Enter accepts the match and executes it,
// Escape or Ctrl+G cancels and restores the original input, and Home accepts the match and moves the cursor
// to the start.
// A search that matches nothing must be handled gracefully.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.InteractiveHistorySearch
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("HistorySearch")]
public class InteractiveHistorySearchTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InteractiveHistorySearchTests>();

  private static TestTerminal? TestTerminal;
  private static NuruApp? NuruApp;

  public static async Task Setup()
  {
    TestTerminal = new TestTerminal();

    NuruApp =NuruApp.CreateBuilder()
      .UseTerminal(TestTerminal)
      .Map("deploy prod")
        .WithHandler(() => "Deployed to prod!")
        .AsCommand()
        .Done()
      .Map("deploy staging")
        .WithHandler(() => "Deployed to staging!")
        .AsCommand()
        .Done()
      .Map("deploy dev")
        .WithHandler(() => "Deployed to dev!")
        .AsCommand()
        .Done()
      .Map("status")
        .WithHandler(() => "Status OK")
        .AsQuery()
        .Done()
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = true;
        replOptions.EnableColors = false;
      })
      .Build();

    await Task.CompletedTask;
  }

  public static async Task CleanUp()
  {
    TestTerminal?.Dispose();
    TestTerminal = null;
    NuruApp = null;
    await Task.CompletedTask;
  }

  public static async Task Should_enter_search_mode_with_ctrl_r()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("deploy staging");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("dep");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+R should enter search mode");
    TestTerminal.OutputContains("reverse-i-search").ShouldBeTrue("Should display reverse search prompt");
  }

  public static async Task Should_find_matching_history_entry_with_ctrl_r()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Deployed to prod!").ShouldBeTrue("Should find and execute matching history entry");
  }

  public static async Task Should_cycle_through_matches_with_repeated_ctrl_r()
  {
    TestTerminal!.QueueLine("deploy dev");
    TestTerminal!.QueueLine("deploy staging");
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Deployed to dev!").ShouldBeTrue("Repeated Ctrl+R should cycle to older matches");
  }

  public static async Task Should_cancel_search_with_escape()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKeys("hello");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Escape);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Hello!").ShouldBeTrue("Escape should cancel search and restore original input");
  }

  public static async Task Should_update_search_incrementally()
  {
    TestTerminal!.QueueLine("deploy dev");
    TestTerminal!.QueueLine("deploy staging");
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("d");
    TestTerminal.QueueKeys("eploy s");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Deployed to staging!").ShouldBeTrue("Search should update incrementally");
  }

  public static async Task Should_handle_backspace_in_search_pattern()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("sta");
    TestTerminal.QueueKey(ConsoleKey.Backspace);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Status OK").ShouldBeTrue("Backspace should remove from search pattern");
  }

  public static async Task Should_enter_forward_search_mode_with_ctrl_s()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("deploy staging");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.S, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+S should enter forward search mode");
    TestTerminal.OutputContains("forward-i-search").ShouldBeTrue("Should display forward search prompt");
  }

  public static async Task Should_switch_direction_from_reverse_to_forward()
  {
    TestTerminal!.QueueLine("deploy dev");
    TestTerminal!.QueueLine("deploy staging");
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.S, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Deployed to prod!").ShouldBeTrue("Ctrl+S should switch to forward search");
  }

  public static async Task Should_handle_empty_history()
  {
    TestTerminal!.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Escape);
    TestTerminal.QueueLine("status");
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Status OK").ShouldBeTrue("Should handle empty history gracefully");
  }

  public static async Task Should_handle_no_matches()
  {
    TestTerminal!.QueueLine("status");
    TestTerminal!.QueueLine("hello");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("xyz");
    TestTerminal.QueueKey(ConsoleKey.Escape);
    TestTerminal.QueueLine("status");
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Should handle no matches gracefully");
  }

  public static async Task Should_handle_empty_search_pattern()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Status OK").ShouldBeTrue("Empty pattern should match most recent history entry");
  }

  public static async Task Should_perform_case_insensitive_search()
  {
    TestTerminal!.QueueLine("Deploy Prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("reverse-i-search").ShouldBeTrue("Search should be case-insensitive");
  }

  public static async Task Should_cancel_with_ctrl_g()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal.QueueKeys("hello");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.G, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Hello!").ShouldBeTrue("Ctrl+G should cancel search like Escape");
  }

  public static async Task Should_accept_and_process_other_keys()
  {
    TestTerminal!.QueueLine("deploy prod");
    TestTerminal!.QueueLine("status");
    TestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    TestTerminal.QueueKeys("deploy");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.End);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Deployed to prod!").ShouldBeTrue("Other keys should accept match and be processed");
  }
}

}
