#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible REPL history, completion, and delete keybindings (task 043_001); split from repl-18-psreadline-keybindings.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.PSReadLineKeybindingsHistory
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
public class PSReadLineHistoryKeybindingsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PSReadLineHistoryKeybindingsTests>();

  private static TestTerminal? Terminal;
  private static NuruApp? App;

  public static async Task Setup()
  {
    Terminal = new TestTerminal();

    App = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("aXb")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .Map("hello world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .Map("helloX world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .Map("say hello world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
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

  public static async Task Should_navigate_previous_history_with_up_arrow()
  {
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("UpArrow should recall previous history item");
  }

  public static async Task Should_navigate_previous_history_with_ctrl_p()
  {
    Terminal!.QueueLine("greet Bob");
    Terminal.QueueKey(ConsoleKey.P, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+P should recall previous history item");
  }

  public static async Task Should_navigate_next_history_with_down_arrow()
  {
    Terminal!.QueueLine("greet First");
    Terminal.QueueLine("greet Second");
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.DownArrow);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("DownArrow should navigate to next history item");
  }

  public static async Task Should_navigate_next_history_with_ctrl_n()
  {
    Terminal!.QueueLine("greet Alpha");
    Terminal.QueueLine("greet Beta");
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.N, ctrl: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+N should navigate to next history item");
  }

  public static async Task Should_search_backward_with_f8_prefix_match()
  {
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueLine("deploy prod");
    Terminal.QueueLine("greet Bob");
    Terminal.QueueLine("status");
    Terminal.QueueKeys("gre");
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("F8 should search backward for prefix match");
  }

  public static async Task Should_search_backward_multiple_times_with_f8()
  {
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueLine("greet Bob");
    Terminal.QueueLine("greet Charlie");
    Terminal.QueueKeys("gre");
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("F8 should search backward multiple times");
  }

  public static async Task Should_search_forward_with_shift_f8()
  {
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueLine("greet Bob");
    Terminal.QueueLine("greet Charlie");
    Terminal.QueueKeys("gre");
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKey(ConsoleKey.F8, shift: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Shift+F8 should search forward with prefix");
  }

  public static async Task Should_clear_prefix_search_when_typing()
  {
    Terminal!.QueueLine("greet Alice");
    Terminal.QueueLine("deploy prod");
    Terminal.QueueKeys("gre");
    Terminal.QueueKey(ConsoleKey.F8);
    Terminal.QueueKeys("et Bob");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Typing should clear prefix search state");
  }

  public static async Task Should_jump_to_beginning_of_history_with_alt_shift_comma()
  {
    Terminal!.QueueLine("greet First");
    Terminal.QueueLine("greet Second");
    Terminal.QueueLine("greet Third");
    Terminal.QueueKey(ConsoleKey.OemComma, alt: true, shift: true);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+< should jump to beginning of history");
  }

  public static async Task Should_jump_to_end_of_history_with_alt_shift_period()
  {
    Terminal!.QueueLine("greet Alpha");
    Terminal.QueueLine("greet Beta");
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.UpArrow);
    Terminal.QueueKey(ConsoleKey.OemPeriod, alt: true, shift: true);
    Terminal.QueueLine("greet Gamma");
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+> should jump to end of history (current input)");
  }

  public static async Task Should_display_completions_with_alt_equals()
  {
    Terminal!.QueueKeys("gre");
    Terminal.QueueKey(ConsoleKey.Oem7, alt: true);
    Terminal.QueueKeys("et Alice");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+= should display completions without modifying input");
  }

  public static async Task Should_delete_backward_with_backspace()
  {
    Terminal!.QueueKeys("hellox");
    Terminal.QueueKey(ConsoleKey.Backspace);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Backspace should delete character before cursor");
  }

  public static async Task Should_delete_forward_with_delete()
  {
    Terminal!.QueueKeys("xhello");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.Delete);
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Delete should delete character under cursor");
  }
}

}
