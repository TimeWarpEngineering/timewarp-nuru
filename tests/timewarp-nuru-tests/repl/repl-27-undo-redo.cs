#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible undo and redo in the REPL line editor (task 043-005).
#endregion

#region Design
// Regression: TrimToCapacity reversed the list twice, so exceeding MaxCapacity re-pushed entries inverted
// and undo walked from the oldest state. After trimming, undo must pop newest first.
// A new edit clears the redo stack. Consecutive character inputs are grouped into one undo unit.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.UndoRedo
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("UndoRedo")]
public class UndoRedoTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UndoRedoTests>();

  public static async Task UndoStack_should_save_and_restore_state()
  {
    UndoStack stack = new();

    stack.SaveState("hello", 5, isCharacterInput: false);
    UndoUnit? undone = stack.Undo("hello world", 11);

    undone.HasValue.ShouldBeTrue("Should have state to undo");
    undone!.Value.Text.ShouldBe("hello", "Undone text should match");
    undone.Value.CursorPosition.ShouldBe(5, "Undone cursor should match");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_preserve_order_when_trimmed_past_capacity()
  {
    UndoStack stack = new(maxCapacity: 3);
    for (int i = 1; i <= 5; i++)
    {
      stack.SaveState($"state-{i}", i, isCharacterInput: false);
    }

    stack.UndoCount.ShouldBe(3, "Should be trimmed to MaxCapacity");

    UndoUnit? first = stack.Undo("current", 0);
    first!.Value.Text.ShouldBe("state-5", "First undo should restore the newest saved state");

    UndoUnit? second = stack.Undo("state-5", 5);
    second!.Value.Text.ShouldBe("state-4", "Second undo should walk backward in time");

    UndoUnit? third = stack.Undo("state-4", 4);
    third!.Value.Text.ShouldBe("state-3", "Third undo should walk backward in time");

    stack.CanUndo.ShouldBeFalse("Oldest states (1, 2) should have been trimmed away");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_support_redo()
  {
    UndoStack stack = new();
    stack.SaveState("hello", 5, isCharacterInput: false);
    stack.Undo("hello world", 11);

    UndoUnit? redone = stack.Redo("hello", 5);

    redone.HasValue.ShouldBeTrue("Should have state to redo");
    redone!.Value.Text.ShouldBe("hello world", "Redone text should match");
    redone.Value.CursorPosition.ShouldBe(11, "Redone cursor should match");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_clear_redo_on_new_edit()
  {
    UndoStack stack = new();
    stack.SaveState("hello", 5, isCharacterInput: false);
    stack.Undo("hello world", 11);
    stack.CanRedo.ShouldBeTrue("Should be able to redo before new edit");

    stack.SaveState("hello", 5, isCharacterInput: false);

    stack.CanRedo.ShouldBeFalse("Redo stack should be cleared after new edit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_group_consecutive_characters()
  {
    UndoStack stack = new();

    stack.SaveState("", 0, isCharacterInput: true);
    stack.SaveState("h", 1, isCharacterInput: true);
    stack.SaveState("he", 2, isCharacterInput: true);
    stack.SaveState("hel", 3, isCharacterInput: true);

    stack.UndoCount.ShouldBe(1, "Consecutive characters should be grouped into one undo unit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_end_grouping_on_non_character()
  {
    UndoStack stack = new();
    stack.SaveState("", 0, isCharacterInput: true);
    stack.SaveState("hello", 5, isCharacterInput: false);

    stack.UndoCount.ShouldBe(2, "Non-character edit should end grouping and create new unit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_return_initial_state()
  {
    UndoStack stack = new();
    stack.SetInitialState("initial", 7);

    UndoUnit initial = stack.GetInitialState();

    initial.Text.ShouldBe("initial", "Initial text should match");
    initial.CursorPosition.ShouldBe(7, "Initial cursor should match");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_typed_text_with_ctrl_z()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKeys("bye");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("bye")
        .WithHandler(() => "Goodbye!")
        .AsQuery()
        .Done()
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!").ShouldBeTrue("Undo should have cleared typed text");
  }

  public static async Task Should_undo_kill_operation()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.K, ctrl: true);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello world")
        .WithHandler(() => "Full text!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Full text!").ShouldBeTrue("Undo should restore killed text");
  }

  public static async Task Should_redo_with_ctrl_shift_z()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Hello!").ShouldBeTrue("Redo should restore undone text");
  }

  public static async Task Should_multiple_undo_operations()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("abc");
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("abc")
        .WithHandler(() => "ABC!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ABC!").ShouldBeTrue("Multiple undos should restore deleted chars");
  }

  public static async Task Should_revert_line_with_alt_r()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKeys(" world");
    terminal.QueueKey(ConsoleKey.R, alt: true);
    terminal.QueueKeys("status");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status")
        .WithHandler(() => "OK!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("OK!").ShouldBeTrue("RevertLine should clear all changes");
  }

  public static async Task Should_handle_empty_undo_stack()
  {
    using TestTerminal terminal = new();
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Hello!").ShouldBeTrue("Empty undo should be handled gracefully");
  }

  public static async Task Should_handle_empty_redo_stack()
  {
    using TestTerminal terminal = new();
    terminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Hello!").ShouldBeTrue("Empty redo should be handled gracefully");
  }

  public static async Task Should_clear_redo_after_new_edit()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKeys("x");
    terminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("x")
        .WithHandler(() => "X!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("X!").ShouldBeTrue("Redo should be cleared after new edit");
  }
}

}
