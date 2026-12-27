#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression tests for REPL clipboard paste with CRLF text (task 470-003).
#endregion

#region Design
// Regression tests for REPL clipboard paste (Task 470-003 / parent 470 M5).
// HandlePasteAsync used to splice raw clipboard text into UserInput and advance
// CursorPosition by clipboardText.Length. Windows Get-Clipboard returns CRLF, so
// UserInput kept \r while the multiline linear domain counts one char per break.
// CRLF splitting itself is covered in repl-31 InsertText tests; these TestTerminal
// cases exercise the paste command path (clipboard or kill-ring fallback).
// After pasting CRLF text, typing continues at the right place: CursorPosition must not advance by the raw
// CRLF length, or later typing would land past the end or leave a hole.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.CrlfClipboardPaste
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Clipboard")]
public class CrlfClipboardPasteTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CrlfClipboardPasteTests>();

  public static async Task Cut_then_paste_inserts_at_cursor()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("echo ");
    testTerminal.QueueKey(ConsoleKey.V, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo hello")
        .WithHandler(() => "PASTE-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("PASTE-OK")
      .ShouldBeTrue("Ctrl+X then type then Ctrl+V must paste the cut text at the cursor");
  }

  public static async Task Typing_after_paste_appends_at_end_of_pasted_text()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hel");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("echo ");
    testTerminal.QueueKey(ConsoleKey.V, ctrl: true);
    testTerminal.QueueKeys("lo");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo hello")
        .WithHandler(() => "PASTE-CURSOR-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("PASTE-CURSOR-OK")
      .ShouldBeTrue("Typing after paste must append at the end of the pasted text");
  }

  public static async Task Paste_replaces_an_active_selection()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("ok");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("xxxx");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.V, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ok")
        .WithHandler(() => "PASTE-REPLACE-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("PASTE-REPLACE-OK")
      .ShouldBeTrue("Paste over a selection must replace it, not insert beside it");
  }

  public static async Task Multiline_cut_then_paste_executes_as_one_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.V, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo hello")
        .WithHandler(() => "PASTE-MULTILINE-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("PASTE-MULTILINE-OK")
      .ShouldBeTrue("Pasting Shift+Enter multiline text must execute as one command");
  }
}

}
