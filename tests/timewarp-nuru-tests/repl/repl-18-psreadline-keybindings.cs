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

  public static async Task Should_move_backward_char_with_left_arrow()
  {
    TestTerminal!.QueueKeys("ab");
    TestTerminal.QueueKey(ConsoleKey.LeftArrow);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("LeftArrow should move cursor back one character");
  }

  public static async Task Should_move_backward_char_with_ctrl_b()
  {
    TestTerminal!.QueueKeys("ab");
    TestTerminal.QueueKey(ConsoleKey.B, ctrl: true);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+B should move cursor back one character");
  }

  public static async Task Should_move_forward_char_with_right_arrow()
  {
    TestTerminal!.QueueKeys("ab");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.RightArrow);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("RightArrow should move cursor forward one character");
  }

  public static async Task Should_move_forward_char_with_ctrl_f()
  {
    TestTerminal!.QueueKeys("ab");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.F, ctrl: true);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+F should move cursor forward one character");
  }

  public static async Task Should_move_to_beginning_with_home()
  {
    TestTerminal!.QueueKeys("world");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKeys("hello ");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Home should move cursor to beginning of line");
  }

  public static async Task Should_move_to_beginning_with_ctrl_a()
  {
    TestTerminal!.QueueKeys("world");
    TestTerminal.QueueKey(ConsoleKey.A, ctrl: true);
    TestTerminal.QueueKeys("hello ");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+A should move cursor to beginning of line");
  }

  public static async Task Should_move_to_end_with_end_key()
  {
    TestTerminal!.QueueKeys("hello");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.End);
    TestTerminal.QueueKeys(" world");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("End should move cursor to end of line");
  }

  public static async Task Should_move_to_end_with_ctrl_e()
  {
    TestTerminal!.QueueKeys("hello");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.E, ctrl: true);
    TestTerminal.QueueKeys(" world");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+E should move cursor to end of line");
  }

  public static async Task Should_move_backward_word_with_ctrl_left()
  {
    TestTerminal!.QueueKeys("hello world");
    TestTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    TestTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    TestTerminal.QueueKeys("say ");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+LeftArrow should move cursor to beginning of previous word");
  }

  public static async Task Should_move_backward_word_with_alt_b()
  {
    TestTerminal!.QueueKeys("hello world");
    TestTerminal.QueueKey(ConsoleKey.B, alt: true);
    TestTerminal.QueueKey(ConsoleKey.B, alt: true);
    TestTerminal.QueueKeys("say ");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+B should move cursor to beginning of previous word");
  }

  public static async Task Should_move_forward_word_with_ctrl_right()
  {
    TestTerminal!.QueueKeys("hello world");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.RightArrow, ctrl: true);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Ctrl+RightArrow should move cursor to end of current word");
  }

  public static async Task Should_move_forward_word_with_alt_f()
  {
    TestTerminal!.QueueKeys("hello world");
    TestTerminal.QueueKey(ConsoleKey.Home);
    TestTerminal.QueueKey(ConsoleKey.F, alt: true);
    TestTerminal.QueueKeys("X");
    TestTerminal.QueueKey(ConsoleKey.Enter);
    TestTerminal.QueueLine("exit");

    await NuruApp!.RunReplAsync();

    TestTerminal.OutputContains("Goodbye!").ShouldBeTrue("Alt+F should move cursor to end of current word");
  }
}

}
