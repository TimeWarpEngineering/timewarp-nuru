#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the MultilineBuffer data model used by the REPL line editor (task 043-009).
#endregion

#region Design
// SetText splits LF, CRLF and bare CR into lines. GetFullText joins them with LF.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.MultilineBufferTests
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Multiline")]
public class MultilineBufferTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultilineBufferTests>();

  public static async Task Should_initialize_with_empty_line()
  {
    MultilineBuffer multilineBuffer = new();

    multilineBuffer.LineCount.ShouldBe(1, "Should start with one empty line");
    multilineBuffer.Lines[0].ShouldBe("", "First line should be empty");
    multilineBuffer.MultilineCursor.Line.ShouldBe(0, "Cursor should be on line 0");
    multilineBuffer.MultilineCursor.Column.ShouldBe(0, "Cursor should be at column 0");
    multilineBuffer.IsMultiline.ShouldBeFalse("Should not be multiline initially");

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_string_for_full_text_when_empty()
  {
    MultilineBuffer multilineBuffer = new();

    string fullText = multilineBuffer.GetFullText();

    fullText.ShouldBe("", "Full text should be empty string");

    await Task.CompletedTask;
  }

  public static async Task Should_set_single_line_text()
  {
    MultilineBuffer multilineBuffer = new();

    multilineBuffer.SetText("hello world");

    multilineBuffer.LineCount.ShouldBe(1, "Should have one line");
    multilineBuffer.Lines[0].ShouldBe("hello world", "Line content should match");
    multilineBuffer.MultilineCursor.Line.ShouldBe(0, "Cursor should be on line 0");
    multilineBuffer.MultilineCursor.Column.ShouldBe(11, "Cursor should be at end of line");

    await Task.CompletedTask;
  }

  public static async Task Should_set_multiline_text()
  {
    MultilineBuffer multilineBuffer = new();

    multilineBuffer.SetText("line one\nline two\nline three");

    multilineBuffer.LineCount.ShouldBe(3, "Should have three lines");
    multilineBuffer.Lines[0].ShouldBe("line one", "First line should match");
    multilineBuffer.Lines[1].ShouldBe("line two", "Second line should match");
    multilineBuffer.Lines[2].ShouldBe("line three", "Third line should match");
    multilineBuffer.IsMultiline.ShouldBeTrue("Should be multiline");
    multilineBuffer.MultilineCursor.Line.ShouldBe(2, "Cursor should be on last line");
    multilineBuffer.MultilineCursor.Column.ShouldBe(10, "Cursor should be at end of last line");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_windows_line_endings()
  {
    MultilineBuffer multilineBuffer = new();

    multilineBuffer.SetText("line one\r\nline two");

    multilineBuffer.LineCount.ShouldBe(2, "Should handle CRLF");
    multilineBuffer.Lines[0].ShouldBe("line one", "First line should match");
    multilineBuffer.Lines[1].ShouldBe("line two", "Second line should match");

    await Task.CompletedTask;
  }

  public static async Task Should_add_new_line_at_end()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("first line");

    multilineBuffer.AddLine();

    multilineBuffer.LineCount.ShouldBe(2, "Should have two lines");
    multilineBuffer.Lines[0].ShouldBe("first line", "First line unchanged");
    multilineBuffer.Lines[1].ShouldBe("", "Second line is empty");
    multilineBuffer.MultilineCursor.Line.ShouldBe(1, "Cursor on new line");
    multilineBuffer.MultilineCursor.Column.ShouldBe(0, "Cursor at start of new line");

    await Task.CompletedTask;
  }

  public static async Task Should_split_line_at_cursor()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("hello world");
    multilineBuffer.SetCursor(0, 5);

    multilineBuffer.AddLine();

    multilineBuffer.LineCount.ShouldBe(2, "Should have two lines");
    multilineBuffer.Lines[0].ShouldBe("hello", "First line is before cursor");
    multilineBuffer.Lines[1].ShouldBe(" world", "Second line is after cursor");
    multilineBuffer.MultilineCursor.Line.ShouldBe(1, "Cursor on new line");
    multilineBuffer.MultilineCursor.Column.ShouldBe(0, "Cursor at start of new line");

    await Task.CompletedTask;
  }

  public static async Task Should_add_line_at_start()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("existing line");
    multilineBuffer.SetCursor(0, 0);

    multilineBuffer.AddLine();

    multilineBuffer.LineCount.ShouldBe(2, "Should have two lines");
    multilineBuffer.Lines[0].ShouldBe("", "First line is empty");
    multilineBuffer.Lines[1].ShouldBe("existing line", "Original content on second line");

    await Task.CompletedTask;
  }

  public static async Task Should_treat_bare_cr_as_one_break()
  {
    MultilineBuffer multilineBuffer = new();

    multilineBuffer.SetText("line one\rline two");

    multilineBuffer.LineCount.ShouldBe(2, "Bare CR is one break");
    multilineBuffer.Lines[0].ShouldBe("line one");
    multilineBuffer.Lines[1].ShouldBe("line two");
    multilineBuffer.GetFullText().ShouldBe("line one\nline two");

    await Task.CompletedTask;
  }
}

}
