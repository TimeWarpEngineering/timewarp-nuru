#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression tests for HandleCharacter with a stale selection after a non-selection buffer mutation (task
// 470-002).
#endregion

#region Design
// Regression tests for HandleCharacter with a stale selection after a non-selection
// buffer mutation (Task 470-002 / parent 470 M4).
// Shift+Left then Ctrl+K (or select-all then Up to a shorter history entry) left
// SelectionState.End past UserInput.Length; typing then threw ArgumentOutOfRangeException.
// Each test repros a stale selection whose End is past the current buffer, so a typed character must not
// throw ArgumentOutOfRangeException. Cases: Ctrl+K after selecting a suffix, Up-arrow to a shorter history
// entry after select-all, and undo restoring a shorter buffer.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.StaleSelectionCharacterInsert
{

[TestTag("REPL")]
[TestTag("Selection")]
public class StaleSelectionCharacterInsertTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StaleSelectionCharacterInsertTests>();

  public static async Task Typing_after_shift_left_then_kill_line_does_not_throw()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.K, ctrl: true);
    testTerminal.QueueKeys("x");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hellx")
        .WithHandler(() => "KILL-REPRO-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("KILL-REPRO-OK")
      .ShouldBeTrue("Shift+Left, Ctrl+K, then type must insert at the kill point, not throw");
  }

  public static async Task Typing_after_select_all_then_shorter_history_does_not_throw()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("hi");
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.UpArrow);
    testTerminal.QueueKeys("x");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hi")
        .WithHandler(() => "SEED-HI")
        .AsQuery()
        .Done()
      .Map("hix")
        .WithHandler(() => "HISTORY-REPRO-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("HISTORY-REPRO-OK")
      .ShouldBeTrue("Select-all, Up to shorter history, then type must append at the history cursor, not throw");
  }

  public static async Task Typing_after_select_all_then_undo_to_shorter_buffer_does_not_throw()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("ab");
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKeys("cdef");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKeys("x");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("abx")
        .WithHandler(() => "UNDO-REPRO-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("UNDO-REPRO-OK")
      .ShouldBeTrue("Select-all, undo to a shorter buffer, then type must insert at the restored cursor, not throw");
  }
}

}
