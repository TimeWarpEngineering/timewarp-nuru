#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Tests multiline editing functionality in the REPL.
// Validates Shift+Enter behavior, line splitting, continuation prompts,
// history integration, and mode reset after execution.
#endregion

#region Design
// A multiline quoted string is a single argument, with quotes stripped and the newline preserved.
// After multiline input, single-line commands must still work. If multiline mode did not reset, the next
// command would not be recognized.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.MultilineEditing
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Multiline")]
public class MultilineEditingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultilineEditingTests>();

  public static async Task Should_split_line_at_cursor_with_shift_enter()
  {
    #region Purpose
    // Shift+Enter splits the current line at the cursor position.
    // Input "echo helloworld" split at position 10 becomes "echo hello" + "world".
    // When executed, multiline input joins with space → "echo hello world".
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo helloworld");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {*args}")
        .WithHandler((string[] args) => $"ECHO:{string.Join(" ", args)}")
        .AsCommand()
        .Done()
      .Map("hello")
        .WithHandler(() => "SHOULD NOT EXECUTE")
        .AsCommand()
        .Done()
      .Map("world")
        .WithHandler(() => "SHOULD NOT EXECUTE")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:").ShouldBeTrue("Echo route should execute");
    testTerminal.OutputContains("hello").ShouldBeTrue("First part should be in output");
    testTerminal.OutputContains("world").ShouldBeTrue("Second part should be in output");
    testTerminal.OutputContains("SHOULD NOT EXECUTE").ShouldBeFalse("hello/world should not execute separately");
  }

  public static async Task Should_add_multiple_lines_with_shift_enter()
  {
    #region Purpose
    // shift-enter is used as a separator like space when matching commands
    #endregion

    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line3");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("line1 line2 line3")
        .WithHandler(() => "command-matched")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("command-matched").ShouldBeTrue("All three lines should be executed as one command");
  }

  public static async Task Should_execute_full_multiline_input_on_enter()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("--env production");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"DEPLOYED: {env}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("DEPLOYED: production").ShouldBeTrue("Deploy command should execute with env parameter");
  }

  public static async Task Should_add_multiline_input_to_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("testcmd");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("arg1");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("history");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("testcmd {*args}")
        .WithHandler((string[] args) => { _ = args; return "OK"; })
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Command History:").ShouldBeTrue("History command should display");
    testTerminal.OutputContains("testcmd").ShouldBeTrue("Multiline command should be in history");
  }

  public static async Task Should_display_continuation_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("first");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("second");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("first")
        .WithHandler(() => "first-ok")
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "second-ok")
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.ContinuationPrompt = ">> ";
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains(">>").ShouldBeTrue("Should display continuation prompt");
  }

  public static async Task Should_use_custom_continuation_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("first");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("second");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("first")
        .WithHandler(() => "first-ok")
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "second-ok")
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.ContinuationPrompt = "... ";
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("...").ShouldBeTrue("Should display custom continuation prompt");
  }

  public static async Task Should_preserve_newline_inside_quoted_string()
  {
    #region Purpose
    // Verifies that newlines within quotes are preserved as part of the argument,
    // matching PSReadLine behavior. Quotes are stripped but content is preserved.
    #endregion

    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("\"hello");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("world\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:message='{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:message='hello").ShouldBeTrue("First part preserved");
    testTerminal.OutputContains("world'").ShouldBeTrue("Second part preserved");
  }

  public static async Task Should_handle_shift_enter_on_empty_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("content");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("content")
        .WithHandler(() => "content-ok")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("content-ok").ShouldBeTrue("Should handle content after empty first line");
  }

  public static async Task Should_reset_multiline_mode_after_execution()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("multi");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "TEST OK")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("TEST OK").ShouldBeTrue("Single-line command should work after multiline");
  }
}
}

