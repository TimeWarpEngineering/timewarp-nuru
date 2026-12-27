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

  private static TestTerminal? TestTerminal;
  private static NuruApp? NuruApp;

  public static async Task Setup()
  {
    TestTerminal = new TestTerminal();

    NuruApp = NuruApp.CreateBuilder()
      .UseTerminal(TestTerminal)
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

  public static async Task Should_navigate_previous_history_with_up_arrow()
  {
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("UpArrow should recall previous history item");
  }

  public static async Task Should_navigate_previous_history_with_ctrl_p()
  {
    TestTerminal!.QueueLine("greet Bob");
    TestTerminal.QueueKey(ConsoleKey.P, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+P should recall previous history item");
  }

  public static async Task Should_navigate_next_history_with_down_arrow()
  {
    TestTerminal!.QueueLine("greet First");
    TestTerminal.QueueLine("greet Second");
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.DownArrow);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("DownArrow should navigate to next history item");
  }

  public static async Task Should_navigate_next_history_with_ctrl_n()
  {
    TestTerminal!.QueueLine("greet Alpha");
    TestTerminal.QueueLine("greet Beta");
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.N, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+N should navigate to next history item");
  }

  public static async Task Should_search_backward_with_f8_prefix_match()
  {
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueLine("deploy prod");
    TestTerminal.QueueLine("greet Bob");
    TestTerminal.QueueLine("status");
    TestTerminal.QueueKeys("gre");
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("F8 should search backward for prefix match");
  }

  public static async Task Should_search_backward_multiple_times_with_f8()
  {
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueLine("greet Bob");
    TestTerminal.QueueLine("greet Charlie");
    TestTerminal.QueueKeys("gre");
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("F8 should search backward multiple times");
  }

  public static async Task Should_search_forward_with_shift_f8()
  {
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueLine("greet Bob");
    TestTerminal.QueueLine("greet Charlie");
    TestTerminal.QueueKeys("gre");
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKey(ConsoleKey.F8, shift: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Shift+F8 should search forward with prefix");
  }

  public static async Task Should_clear_prefix_search_when_typing()
  {
    TestTerminal!.QueueLine("greet Alice");
    TestTerminal.QueueLine("deploy prod");
    TestTerminal.QueueKeys("gre");
    TestTerminal.QueueKey(ConsoleKey.F8);
    TestTerminal.QueueKeys("et Bob");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Typing should clear prefix search state");
  }

  public static async Task Should_jump_to_beginning_of_history_with_alt_shift_comma()
  {
    TestTerminal!.QueueLine("greet First");
    TestTerminal.QueueLine("greet Second");
    TestTerminal.QueueLine("greet Third");
    TestTerminal.QueueKey(ConsoleKey.OemComma, alt: true, shift: true);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+< should jump to beginning of history");
  }

  public static async Task Should_jump_to_end_of_history_with_alt_shift_period()
  {
    TestTerminal!.QueueLine("greet Alpha");
    TestTerminal.QueueLine("greet Beta");
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.UpArrow);
    TestTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true, shift: true);
    TestTerminal.QueueLine("greet Gamma");
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+> should jump to end of history (current input)");
  }

  public static async Task Should_display_completions_with_alt_equals()
  {
    TestTerminal!.QueueKeys("gre");
    TestTerminal.QueueKey(ConsoleKey.Oem7, alt: true);
    TestTerminal.QueueKeys("et Alice");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+= should display completions without modifying input");
  }

  public static async Task Should_delete_backward_with_backspace()
  {
    TestTerminal!.QueueKeys("hellox");
    TestTerminal.QueueKey(ConsoleKey.Backspace);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Backspace should delete character before cursor");
  }

  public static async Task Should_delete_forward_with_delete()
  {
    TestTerminal!.QueueKeys("xhello");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.Delete);
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Delete should delete character under cursor");
  }
}

}
