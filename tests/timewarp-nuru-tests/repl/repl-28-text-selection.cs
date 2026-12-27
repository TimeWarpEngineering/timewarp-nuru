#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible text selection in the REPL line editor (task 043-006).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.TextSelection
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Selection")]
public class TextSelectionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TextSelectionTests>();

  public static async Task Selection_should_track_anchor_and_cursor()
  {
    Selection selection = new();

    selection.StartAt(5);
    selection.ExtendTo(10);

    selection.IsActive.ShouldBeTrue("Selection should be active");
    selection.Anchor.ShouldBe(5, "Anchor should be at start position");
    selection.Cursor.ShouldBe(10, "Cursor should be at extended position");
    selection.Start.ShouldBe(5, "Start should be minimum of anchor and cursor");
    selection.End.ShouldBe(10, "End should be maximum of anchor and cursor");
    selection.Length.ShouldBe(5, "Length should be end - start");

    await Task.CompletedTask;
  }

  public static async Task Selection_should_handle_backward_selection()
  {
    Selection selection = new();

    selection.StartAt(10);
    selection.ExtendTo(5);

    selection.IsActive.ShouldBeTrue("Selection should be active");
    selection.Anchor.ShouldBe(10, "Anchor should remain at start position");
    selection.Cursor.ShouldBe(5, "Cursor should be at extended position");
    selection.Start.ShouldBe(5, "Start should be minimum (cursor)");
    selection.End.ShouldBe(10, "End should be maximum (anchor)");
    selection.Length.ShouldBe(5, "Length should be 5");

    await Task.CompletedTask;
  }

  public static async Task Selection_should_not_be_active_when_anchor_equals_cursor()
  {
    Selection selection = new();

    selection.StartAt(5);
    selection.ExtendTo(5);

    selection.IsActive.ShouldBeFalse("Selection should not be active when anchor equals cursor");
    selection.Length.ShouldBe(0, "Length should be 0");

    await Task.CompletedTask;
  }

  public static async Task Selection_should_get_selected_text()
  {
    Selection selection = new();
    string text = "hello world";

    selection.StartAt(0);
    selection.ExtendTo(5);
    string selectedText = selection.GetSelectedText(text);

    selectedText.ShouldBe("hello", "Should extract selected portion");

    await Task.CompletedTask;
  }

  public static async Task Selection_should_clear()
  {
    Selection selection = new();
    selection.StartAt(0);
    selection.ExtendTo(5);
    selection.IsActive.ShouldBeTrue("Should be active before clear");

    selection.Clear();

    selection.IsActive.ShouldBeFalse("Should not be active after clear");
    selection.Anchor.ShouldBe(-1, "Anchor should be reset");
    selection.Cursor.ShouldBe(-1, "Cursor should be reset");

    await Task.CompletedTask;
  }

  public static async Task Should_select_backward_char_with_shift_left()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hel")
        .WithHandler(() => "Cut worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Cut worked!").ShouldBeTrue("Shift+Left should select characters backward");
  }

  public static async Task Should_select_forward_char_with_shift_right()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("llo")
        .WithHandler(() => "Forward select worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Forward select worked!").ShouldBeTrue("Shift+Right should select characters forward");
  }

  public static async Task Should_select_backward_word_with_ctrl_shift_left()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello ")
        .WithHandler(() => "Word select backward worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Word select backward worked!").ShouldBeTrue("Ctrl+Shift+Left should select word backward");
  }

  public static async Task Should_select_forward_word_with_ctrl_shift_right()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map(" world")
        .WithHandler(() => "Word select forward worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Word select forward worked!").ShouldBeTrue("Ctrl+Shift+Right should select word forward");
  }

  public static async Task Should_select_to_line_start_with_shift_home()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Shift+Home worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Shift+Home worked!").ShouldBeTrue("Shift+Home should select to line start");
  }

  public static async Task Should_select_to_line_end_with_shift_end()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.End, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test")
        .WithHandler(() => "Shift+End worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Shift+End worked!").ShouldBeTrue("Shift+End should select to line end");
  }

  public static async Task Should_select_all_with_ctrl_shift_a()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("replaced");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("replaced")
        .WithHandler(() => "Select all worked!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Select all worked!").ShouldBeTrue("Ctrl+Shift+A should select all text");
  }
}

}
