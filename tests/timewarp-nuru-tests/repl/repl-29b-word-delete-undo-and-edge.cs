#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins BackwardDeleteWord, word operations with undo, combined word operations, and edge cases; split from repl-29-word-operations.cs.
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
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Backspace, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello ")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Ctrl+Backspace should delete word backward");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_upcase_word()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.U, alt: true);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Undo should revert UpcaseWord");

    await Task.CompletedTask;
  }

  public static async Task Should_undo_swap_characters()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("teh");
    terminal.QueueKey(ConsoleKey.T, ctrl: true);
    terminal.QueueKey(ConsoleKey.Z, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("teh")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Undo should revert SwapCharacters");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_multiple_words()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.C, alt: true);
    terminal.QueueKey(ConsoleKey.C, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("Hello World")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should work on consecutive words");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_input_for_upcase()
  {
    using TestTerminal terminal = new();
    terminal.QueueKey(ConsoleKey.U, alt: true);
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord on empty input should be no-op");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_char_for_swap()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("a");
    terminal.QueueKey(ConsoleKey.T, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("a")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters on single char should be no-op");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_cursor_at_end_for_case_operations()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.U, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Case operation at end of line should be no-op");

    await Task.CompletedTask;
  }
}

}
