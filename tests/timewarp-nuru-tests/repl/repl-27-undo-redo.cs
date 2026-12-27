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
    UndoStack undoStack = new();

    undoStack.SaveState("hello", 5, isCharacterInput: false);
    UndoUnit? undoneUndoUnit = undoStack.Undo("hello world", 11);

    undoneUndoUnit.HasValue.ShouldBeTrue("Should have state to undo");
    undoneUndoUnit!.Value.Text.ShouldBe("hello", "Undone text should match");
    undoneUndoUnit.Value.CursorPosition.ShouldBe(5, "Undone cursor should match");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_preserve_order_when_trimmed_past_capacity()
  {
    UndoStack undoStack = new(maxCapacity: 3);
    for (int i = 1; i <= 5; i++)
    {
      undoStack.SaveState($"state-{i}", i, isCharacterInput: false);
    }

    undoStack.UndoCount.ShouldBe(3, "Should be trimmed to MaxCapacity");

    UndoUnit? firstUndoUnit = undoStack.Undo("current", 0);
    firstUndoUnit!.Value.Text.ShouldBe("state-5", "First undo should restore the newest saved state");

    UndoUnit? secondUndoUnit = undoStack.Undo("state-5", 5);
    secondUndoUnit!.Value.Text.ShouldBe("state-4", "Second undo should walk backward in time");

    UndoUnit? thirdUndoUnit = undoStack.Undo("state-4", 4);
    thirdUndoUnit!.Value.Text.ShouldBe("state-3", "Third undo should walk backward in time");

    undoStack.CanUndo.ShouldBeFalse("Oldest states (1, 2) should have been trimmed away");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_support_redo()
  {
    UndoStack undoStack = new();
    undoStack.SaveState("hello", 5, isCharacterInput: false);
    undoStack.Undo("hello world", 11);

    UndoUnit? redoneUndoUnit = undoStack.Redo("hello", 5);

    redoneUndoUnit.HasValue.ShouldBeTrue("Should have state to redo");
    redoneUndoUnit!.Value.Text.ShouldBe("hello world", "Redone text should match");
    redoneUndoUnit.Value.CursorPosition.ShouldBe(11, "Redone cursor should match");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_clear_redo_on_new_edit()
  {
    UndoStack undoStack = new();
    undoStack.SaveState("hello", 5, isCharacterInput: false);
    undoStack.Undo("hello world", 11);
    undoStack.CanRedo.ShouldBeTrue("Should be able to redo before new edit");

    undoStack.SaveState("hello", 5, isCharacterInput: false);

    undoStack.CanRedo.ShouldBeFalse("Redo stack should be cleared after new edit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_group_consecutive_characters()
  {
    UndoStack undoStack = new();

    undoStack.SaveState("", 0, isCharacterInput: true);
    undoStack.SaveState("h", 1, isCharacterInput: true);
    undoStack.SaveState("he", 2, isCharacterInput: true);
    undoStack.SaveState("hel", 3, isCharacterInput: true);

    undoStack.UndoCount.ShouldBe(1, "Consecutive characters should be grouped into one undo unit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_end_grouping_on_non_character()
  {
    UndoStack undoStack = new();
    undoStack.SaveState("", 0, isCharacterInput: true);
    undoStack.SaveState("hello", 5, isCharacterInput: false);

    undoStack.UndoCount.ShouldBe(2, "Non-character edit should end grouping and create new unit");

    await Task.CompletedTask;
  }

  public static async Task UndoStack_should_return_initial_state()
  {
    UndoStack undoStack = new();
    undoStack.SetInitialState("initial", 7);

    UndoUnit initialUndoUnit = undoStack.GetInitialState();

    initialUndoUnit.Text.ShouldBe("initial", "Initial text should match");
    initialUndoUnit.CursorPosition.ShouldBe(7, "Initial cursor should match");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_typed_text_with_ctrl_z()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKeys("bye");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("bye")
        .WithHandler(() => "Goodbye!")
        .AsQuery()
        .Done()
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!").ShouldBeTrue("Undo should have cleared typed text");
  }

  public static async Task Should_undo_kill_operation()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.K, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello world")
        .WithHandler(() => "Full text!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Full text!").ShouldBeTrue("Undo should restore killed text");
  }

  public static async Task Should_redo_with_ctrl_shift_z()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello!").ShouldBeTrue("Redo should restore undone text");
  }

  public static async Task Should_multiple_undo_operations()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("abc");
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("abc")
        .WithHandler(() => "ABC!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ABC!").ShouldBeTrue("Multiple undos should restore deleted chars");
  }

  public static async Task Should_revert_line_with_alt_r()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKeys(" world");
    testTerminal.QueueKey(ConsoleKey.R, alt: true);
    testTerminal.QueueKeys("status");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => "OK!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("OK!").ShouldBeTrue("RevertLine should clear all changes");
  }

  public static async Task Should_handle_empty_undo_stack()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello!").ShouldBeTrue("Empty undo should be handled gracefully");
  }

  public static async Task Should_handle_empty_redo_stack()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello!").ShouldBeTrue("Empty redo should be handled gracefully");
  }

  public static async Task Should_clear_redo_after_new_edit()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKeys("x");
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("x")
        .WithHandler(() => "X!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("X!").ShouldBeTrue("Redo should be cleared after new edit");
  }
}

}
