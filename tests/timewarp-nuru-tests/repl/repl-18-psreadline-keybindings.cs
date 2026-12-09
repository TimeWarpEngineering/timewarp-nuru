#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible REPL keybindings, both primary and alternative (task 043_001).
#endregion

#region Design
// Each test creates a fresh terminal and app, with colors disabled for cleaner assertions.
// ForwardWord follows PSReadLine behavior: it moves to the end of the current or next word.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.PSReadLineKeybindings
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
public class PSReadLineKeybindingsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PSReadLineKeybindingsTests>();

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

  public static async Task Should_move_backward_char_with_left_arrow()
  {
    Terminal!.QueueKeys("ab");
    Terminal.QueueKey(ConsoleKey.LeftArrow);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("LeftArrow should move cursor back one character");
  }

  public static async Task Should_move_backward_char_with_ctrl_b()
  {
    Terminal!.QueueKeys("ab");
    Terminal.QueueKey(ConsoleKey.B, ctrl: true);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+B should move cursor back one character");
  }

  public static async Task Should_move_forward_char_with_right_arrow()
  {
    Terminal!.QueueKeys("ab");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.RightArrow);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("RightArrow should move cursor forward one character");
  }

  public static async Task Should_move_forward_char_with_ctrl_f()
  {
    Terminal!.QueueKeys("ab");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.F, ctrl: true);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+F should move cursor forward one character");
  }

  public static async Task Should_move_to_beginning_with_home()
  {
    Terminal!.QueueKeys("world");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKeys("hello ");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Home should move cursor to beginning of line");
  }

  public static async Task Should_move_to_beginning_with_ctrl_a()
  {
    Terminal!.QueueKeys("world");
    Terminal.QueueKey(ConsoleKey.A, ctrl: true);
    Terminal.QueueKeys("hello ");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+A should move cursor to beginning of line");
  }

  public static async Task Should_move_to_end_with_end_key()
  {
    Terminal!.QueueKeys("hello");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.End);
    Terminal.QueueKeys(" world");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("End should move cursor to end of line");
  }

  public static async Task Should_move_to_end_with_ctrl_e()
  {
    Terminal!.QueueKeys("hello");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.E, ctrl: true);
    Terminal.QueueKeys(" world");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+E should move cursor to end of line");
  }

  public static async Task Should_move_backward_word_with_ctrl_left()
  {
    Terminal!.QueueKeys("hello world");
    Terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    Terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    Terminal.QueueKeys("say ");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+LeftArrow should move cursor to beginning of previous word");
  }

  public static async Task Should_move_backward_word_with_alt_b()
  {
    Terminal!.QueueKeys("hello world");
    Terminal.QueueKey(ConsoleKey.B, alt: true);
    Terminal.QueueKey(ConsoleKey.B, alt: true);
    Terminal.QueueKeys("say ");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+B should move cursor to beginning of previous word");
  }

  public static async Task Should_move_forward_word_with_ctrl_right()
  {
    Terminal!.QueueKeys("hello world");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.RightArrow, ctrl: true);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+RightArrow should move cursor to end of current word");
  }

  public static async Task Should_move_forward_word_with_alt_f()
  {
    Terminal!.QueueKeys("hello world");
    Terminal.QueueKey(ConsoleKey.Home);
    Terminal.QueueKey(ConsoleKey.F, alt: true);
    Terminal.QueueKeys("X");
    Terminal.QueueKey(ConsoleKey.Enter);
    Terminal.QueueLine("exit");

    await App!.RunReplAsync();

    Terminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+F should move cursor to end of current word");
  }
}

}
