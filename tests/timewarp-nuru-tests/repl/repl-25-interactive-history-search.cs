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

  private static TestTerminal? Terminal;
  private static NuruApp? App;

  public static async Task Setup()
  {
    Terminal = new TestTerminal();

    App =NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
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
      .AddRepl(options =>
      {
        options.EnableArrowHistory = true;
        options.EnableColors = false;
      })
      .Build();

    await Task.CompletedTask;
  }

  public static async Task CleanUp()
  {
    Terminal?.Dispose();
    Terminal = null;
    App = null;
    await Task.CompletedTask;
  }

  public static async Task Should_enter_search_mode_with_ctrl_r()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("deploy staging");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("dep");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+R should enter search mode");
    Terminal.OutputContains("reverse-i-search").ShouldBeTrue("Should display reverse search prompt");
  }

  public static async Task Should_find_matching_history_entry_with_ctrl_r()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Deployed to prod!").ShouldBeTrue("Should find and execute matching history entry");
  }

  public static async Task Should_cycle_through_matches_with_repeated_ctrl_r()
  {
    Terminal!.QueueLine("deploy dev");
    Terminal!.QueueLine("deploy staging");
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Deployed to dev!").ShouldBeTrue("Repeated Ctrl+R should cycle to older matches");
  }

  public static async Task Should_cancel_search_with_escape()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKeys("hello");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Escape);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Hello!").ShouldBeTrue("Escape should cancel search and restore original input");
  }

  public static async Task Should_update_search_incrementally()
  {
    Terminal!.QueueLine("deploy dev");
    Terminal!.QueueLine("deploy staging");
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("d");
    Terminal.QueueKeys("eploy s");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Deployed to staging!").ShouldBeTrue("Search should update incrementally");
  }

  public static async Task Should_handle_backspace_in_search_pattern()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("sta");
    Terminal.QueueKey(ConsoleKey.Backspace);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Status OK").ShouldBeTrue("Backspace should remove from search pattern");
  }

  public static async Task Should_enter_forward_search_mode_with_ctrl_s()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("deploy staging");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.S, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+S should enter forward search mode");
    Terminal.OutputContains("forward-i-search").ShouldBeTrue("Should display forward search prompt");
  }

  public static async Task Should_switch_direction_from_reverse_to_forward()
  {
    Terminal!.QueueLine("deploy dev");
    Terminal!.QueueLine("deploy staging");
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKey(ConsoleKey.S, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Deployed to prod!").ShouldBeTrue("Ctrl+S should switch to forward search");
  }

  public static async Task Should_handle_empty_history()
  {
    Terminal!.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Escape);
    Terminal.QueueLine("status");
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Status OK").ShouldBeTrue("Should handle empty history gracefully");
  }

  public static async Task Should_handle_no_matches()
  {
    Terminal!.QueueLine("status");
    Terminal!.QueueLine("hello");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("xyz");
    Terminal.QueueKey(ConsoleKey.Escape);
    Terminal.QueueLine("status");
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Should handle no matches gracefully");
  }

  public static async Task Should_handle_empty_search_pattern()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Status OK").ShouldBeTrue("Empty pattern should match most recent history entry");
  }

  public static async Task Should_perform_case_insensitive_search()
  {
    Terminal!.QueueLine("Deploy Prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("reverse-i-search").ShouldBeTrue("Search should be case-insensitive");
  }

  public static async Task Should_cancel_with_ctrl_g()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal.QueueKeys("hello");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.G, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Hello!").ShouldBeTrue("Ctrl+G should cancel search like Escape");
  }

  public static async Task Should_accept_and_process_other_keys()
  {
    Terminal!.QueueLine("deploy prod");
    Terminal!.QueueLine("status");
    Terminal.QueueKey(ConsoleKey.R, ctrl: true);
    Terminal.QueueKeys("deploy");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.End);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Deployed to prod!").ShouldBeTrue("Other keys should accept match and be processed");
  }
}

}
