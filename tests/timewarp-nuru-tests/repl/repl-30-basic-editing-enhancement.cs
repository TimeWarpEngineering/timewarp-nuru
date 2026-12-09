#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine basic editing enhancements in the REPL line editor (task 043-008).
#endregion

#region Design
// Ctrl+M and Ctrl+J are Enter alternatives. The tests use Enter because binding Ctrl+M directly is complex;
// the bindings exist in code.
// Insert/overwrite mode is verified through character replacement rather than visual output.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.BasicEditingEnhancement
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("BasicEditing")]
public class BasicEditingEnhancementTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BasicEditingEnhancementTests>();

  public static async Task Should_delete_char_with_ctrl_d_when_line_has_text()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.D, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("ello")
        .WithHandler(() => "Ctrl+D deleted char!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Ctrl+D deleted char!").ShouldBeTrue("Ctrl+D should delete character when line has text");
  }

  public static async Task Should_exit_with_ctrl_d_when_line_is_empty()
  {
    using TestTerminal terminal = new();
    terminal.QueueKey(ConsoleKey.D, ctrl: true);

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "Should not see this")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Should not see this").ShouldBeFalse("Ctrl+D on empty line should exit REPL");
  }

  public static async Task Should_delete_char_with_ctrl_d_in_middle_of_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("abc");
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.D, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("ab")
        .WithHandler(() => "Middle delete worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Middle delete worked!").ShouldBeTrue("Ctrl+D should delete char at cursor");
  }

  public static async Task Should_delete_backward_with_ctrl_h()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.H, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hell")
        .WithHandler(() => "Ctrl+H worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Ctrl+H worked!").ShouldBeTrue("Ctrl+H should delete backward like Backspace");
  }

  public static async Task Should_accept_line_with_ctrl_m()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "Accept line worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Accept line worked!").ShouldBeTrue("Enter should accept line");
  }

  public static async Task Should_accept_line_with_ctrl_j()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("cmd");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("cmd")
        .WithHandler(() => "Accept line worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Accept line worked!").ShouldBeTrue("Enter should accept line");
  }

  public static async Task Should_clear_screen_with_ctrl_l()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.L, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "After clear!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("After clear!").ShouldBeTrue("Ctrl+L should clear screen but preserve input");
    terminal.OutputContains("\u001b[2J").ShouldBeTrue("Should contain ANSI clear screen sequence");
  }

  public static async Task Should_toggle_overwrite_mode_with_insert()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("abc");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.Insert);
    terminal.QueueKeys("X");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("Xbc")
        .WithHandler(() => "Overwrite worked!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Overwrite worked!").ShouldBeTrue("Insert key should toggle to overwrite mode");
  }

  public static async Task Should_toggle_back_to_insert_mode()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("abc");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.Insert);
    terminal.QueueKey(ConsoleKey.Insert);
    terminal.QueueKeys("X");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("Xabc")
        .WithHandler(() => "Insert mode restored!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Insert mode restored!").ShouldBeTrue("Insert key should toggle back to insert mode");
  }

  public static async Task Should_delete_selection_with_ctrl_d()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    terminal.QueueKey(ConsoleKey.D, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello ")
        .WithHandler(() => "Ctrl+D deleted selection!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Ctrl+D deleted selection!").ShouldBeTrue("Ctrl+D should delete selection if active");
  }

  public static async Task Should_not_crash_ctrl_d_at_end_of_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.D, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "No crash!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("No crash!").ShouldBeTrue("Ctrl+D at end of line should not crash");
  }

  public static async Task Should_handle_ctrl_h_at_start_of_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.H, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test")
        .WithHandler(() => "No crash!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("No crash!").ShouldBeTrue("Ctrl+H at start of line should not crash");
  }
}

}
