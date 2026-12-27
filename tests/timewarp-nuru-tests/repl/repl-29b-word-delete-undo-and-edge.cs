#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins BackwardDeleteWord, word operations with undo, combined word operations, and edge cases; split from repl-29-word-operations.cs.
#endregion

#region Design
// QueueKey maps Ctrl+Backspace to BS, the same byte as Linux Ctrl+H. Use a distinct key event
// to exercise the word binding. The PTY test covers the ambiguous byte.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.WordOperationsDeleteUndoEdge
{

[TestTag("REPL")]
public class WordOperationDeleteUndoEdgeTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WordOperationDeleteUndoEdgeTests>();

  public static async Task Should_delete_word_backward_with_ctrl_backspace()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKeyInfo(new ConsoleKeyInfo('\0', ConsoleKey.Backspace, shift: false, alt: false, control: true));
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello ")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Ctrl+Backspace should delete word backward");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_upcase_word()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.U, alt: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Undo should revert UpcaseWord");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_swap_characters()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("teh");
    testTerminal.QueueKey(ConsoleKey.T, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Z, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("teh")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Undo should revert SwapCharacters");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_multiple_words()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.C, alt: true);
    testTerminal.QueueKey(ConsoleKey.C, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("Hello World")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should work on consecutive words");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_input_for_upcase()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.U, alt: true);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord on empty input should be no-op");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_char_for_swap()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("a");
    testTerminal.QueueKey(ConsoleKey.T, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("a")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters on single char should be no-op");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_cursor_at_end_for_case_operations()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.U, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Case operation at end of line should be no-op");

    await Task.CompletedTask;
  }
}

}
