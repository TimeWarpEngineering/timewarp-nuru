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
    using TestTerminal terminal = new();
    terminal.QueueKeys("echo helloworld");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow, ctrl: true);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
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
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ECHO:").ShouldBeTrue("Echo route should execute");
    terminal.OutputContains("hello").ShouldBeTrue("First part should be in output");
    terminal.OutputContains("world").ShouldBeTrue("Second part should be in output");
    terminal.OutputContains("SHOULD NOT EXECUTE").ShouldBeFalse("hello/world should not execute separately");
  }

  public static async Task Should_add_multiple_lines_with_shift_enter()
  {
    #region Purpose
    // shift-enter is used as a separator like space when matching commands
    #endregion

    using TestTerminal terminal = new();
    terminal.QueueKeys("line1");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("line2");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("line3");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("line1 line2 line3")
        .WithHandler(() => "command-matched")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("command-matched").ShouldBeTrue("All three lines should be executed as one command");
  }

  public static async Task Should_execute_full_multiline_input_on_enter()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("deploy");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("--env production");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"DEPLOYED: {env}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("DEPLOYED: production").ShouldBeTrue("Deploy command should execute with env parameter");
  }

  public static async Task Should_add_multiline_input_to_history()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("testcmd");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("arg1");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("history");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("testcmd {*args}")
        .WithHandler((string[] args) => "OK")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Command History:").ShouldBeTrue("History command should display");
    terminal.OutputContains("testcmd").ShouldBeTrue("Multiline command should be in history");
  }

  public static async Task Should_display_continuation_prompt()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("first");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("second");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("first")
        .WithHandler(() => "first-ok")
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "second-ok")
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.EnableColors = false;
        options.ContinuationPrompt = ">> ";
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains(">>").ShouldBeTrue("Should display continuation prompt");
  }

  public static async Task Should_use_custom_continuation_prompt()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("first");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("second");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("first")
        .WithHandler(() => "first-ok")
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "second-ok")
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.EnableColors = false;
        options.ContinuationPrompt = "... ";
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("...").ShouldBeTrue("Should display custom continuation prompt");
  }

  public static async Task Should_preserve_newline_inside_quoted_string()
  {
    #region Purpose
    // Verifies that newlines within quotes are preserved as part of the argument,
    // matching PSReadLine behavior. Quotes are stripped but content is preserved.
    #endregion

    using TestTerminal terminal = new();
    terminal.QueueKeys("echo");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("\"hello");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("world\"");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:message='{message}'")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ECHO:message='hello").ShouldBeTrue("First part preserved");
    terminal.OutputContains("world'").ShouldBeTrue("Second part preserved");
  }

  public static async Task Should_handle_shift_enter_on_empty_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("content");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("content")
        .WithHandler(() => "content-ok")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("content-ok").ShouldBeTrue("Should handle content after empty first line");
  }

  public static async Task Should_reset_multiline_mode_after_execution()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("multi");
    terminal.QueueKey(ConsoleKey.Enter, shift: true);
    terminal.QueueKeys("line");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "TEST OK")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("TEST OK").ShouldBeTrue("Single-line command should work after multiline");
  }
}
}

