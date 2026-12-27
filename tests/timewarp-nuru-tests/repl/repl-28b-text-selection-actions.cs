#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins selection actions, selection clearing, CopyOrCancelLine, and cut/kill-ring integration for REPL text selection; split from repl-28-text-selection.cs.
#endregion

#region Design
// Escape clears the whole line including any selection, so the next typed command executes correctly. Cut
// with no selection does nothing.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.TextSelectionActions
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Selection")]
public class TextSelectionActionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TextSelectionActionsTests>();

  public static async Task Should_delete_selection_with_backspace()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello ")
        .WithHandler(() => "Backspace delete worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Backspace delete worked!").ShouldBeTrue("Backspace should delete selection");
  }

  public static async Task Should_delete_selection_with_delete_key()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.Delete);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello ")
        .WithHandler(() => "Delete key worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Delete key worked!").ShouldBeTrue("Delete should delete selection");
  }

  public static async Task Should_replace_selection_when_typing()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKeys("universe");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello universe")
        .WithHandler(() => "Replace worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Replace worked!").ShouldBeTrue("Typing should replace selection");
  }

  public static async Task Should_clear_selection_on_cursor_movement()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello world")
        .WithHandler(() => "Selection cleared!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Selection cleared!").ShouldBeTrue("Non-shift movement should clear selection");
  }

  public static async Task Should_clear_selection_with_escape()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("wrongcmd");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Escape cleared!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Escape cleared!").ShouldBeTrue("Escape should clear line and selection");
  }

  public static async Task Should_cancel_line_with_ctrl_c_when_no_selection()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.C, ctrl: true);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Cancel worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Cancel worked!").ShouldBeTrue("Ctrl+C with no selection should cancel line");
  }

  public static async Task Should_add_cut_text_to_kill_ring()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello world")
        .WithHandler(() => "Kill ring worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Kill ring worked!").ShouldBeTrue("Cut should add to kill ring for yank");
  }
}

}
