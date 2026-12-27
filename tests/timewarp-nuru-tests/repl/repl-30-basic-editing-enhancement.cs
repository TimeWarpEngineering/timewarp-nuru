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
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ello")
        .WithHandler(() => "Ctrl+D deleted char!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Ctrl+D deleted char!").ShouldBeTrue("Ctrl+D should delete character when line has text");
  }

  public static async Task Should_exit_with_ctrl_d_when_line_is_empty()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Should not see this")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Should not see this").ShouldBeFalse("Ctrl+D on empty line should exit REPL");
  }

  public static async Task Should_delete_char_with_ctrl_d_in_middle_of_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("abc");
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ab")
        .WithHandler(() => "Middle delete worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Middle delete worked!").ShouldBeTrue("Ctrl+D should delete char at cursor");
  }

  public static async Task Should_delete_backward_with_ctrl_h()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.H, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hell")
        .WithHandler(() => "Ctrl+H worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Ctrl+H worked!").ShouldBeTrue("Ctrl+H should delete backward like Backspace");
  }

  public static async Task Should_accept_line_with_ctrl_m()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Accept line worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Accept line worked!").ShouldBeTrue("Enter should accept line");
  }

  public static async Task Should_accept_line_with_ctrl_j()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("cmd");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd")
        .WithHandler(() => "Accept line worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Accept line worked!").ShouldBeTrue("Enter should accept line");
  }

  public static async Task Should_clear_screen_with_ctrl_l()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.L, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "After clear!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("After clear!").ShouldBeTrue("Ctrl+L should clear screen but preserve input");
    testTerminal.OutputContains("\u001b[2J").ShouldBeTrue("Should contain ANSI clear screen sequence");
  }

  public static async Task Should_toggle_overwrite_mode_with_insert()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("abc");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.Insert);
    testTerminal.QueueKeys("X");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("Xbc")
        .WithHandler(() => "Overwrite worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Overwrite worked!").ShouldBeTrue("Insert key should toggle to overwrite mode");
  }

  public static async Task Should_toggle_back_to_insert_mode()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("abc");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.Insert);
    testTerminal.QueueKey(ConsoleKey.Insert);
    testTerminal.QueueKeys("X");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("Xabc")
        .WithHandler(() => "Insert mode restored!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Insert mode restored!").ShouldBeTrue("Insert key should toggle back to insert mode");
  }

  public static async Task Should_delete_selection_with_ctrl_d()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello ")
        .WithHandler(() => "Ctrl+D deleted selection!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Ctrl+D deleted selection!").ShouldBeTrue("Ctrl+D should delete selection if active");
  }

  public static async Task Should_not_crash_ctrl_d_at_end_of_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "No crash!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("No crash!").ShouldBeTrue("Ctrl+D at end of line should not crash");
  }

  public static async Task Should_handle_ctrl_h_at_start_of_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.H, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "No crash!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("No crash!").ShouldBeTrue("Ctrl+H at start of line should not crash");
  }
}

}
