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
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello ")
        .WithHandler(() => "Backspace delete worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Backspace delete worked!").ShouldBeTrue("Backspace should delete selection");
  }

  public static async Task Should_delete_selection_with_delete_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.Delete);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello ")
        .WithHandler(() => "Delete key worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Delete key worked!").ShouldBeTrue("Delete should delete selection");
  }

  public static async Task Should_replace_selection_when_typing()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    terminal.QueueKeys("universe");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello universe")
        .WithHandler(() => "Replace worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Replace worked!").ShouldBeTrue("Typing should replace selection");
  }

  public static async Task Should_clear_selection_on_cursor_movement()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    terminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.X, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello world")
        .WithHandler(() => "Selection cleared!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Selection cleared!").ShouldBeTrue("Non-shift movement should clear selection");
  }

  public static async Task Should_clear_selection_with_escape()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("wrongcmd");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    terminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "Escape cleared!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Escape cleared!").ShouldBeTrue("Escape should clear line and selection");
  }

  public static async Task Should_cancel_line_with_ctrl_c_when_no_selection()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.C, ctrl: true);
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "Cancel worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Cancel worked!").ShouldBeTrue("Ctrl+C with no selection should cancel line");
  }

  public static async Task Should_add_cut_text_to_kill_ring()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.X, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello world")
        .WithHandler(() => "Kill ring worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Kill ring worked!").ShouldBeTrue("Cut should add to kill ring for yank");
  }
}

}
