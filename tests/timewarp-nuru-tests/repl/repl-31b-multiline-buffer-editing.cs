#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins MultilineBuffer full-text, clear, and position conversion (task 043-009); split from repl-31-multiline-buffer.cs.
#endregion

#region Design
// Regression: CursorToPosition, and GetFullText must agree so linear positions index into the
// text on every platform. GetFullText joins lines with \n on every platform, because the cursor-mapping math
// counts one char per line break. Environment.NewLine broke cursor positions on Windows.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.MultilineBufferTestsEditing
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("Multiline")]
public class MultilineBufferEditingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultilineBufferEditingTests>();

  public static async Task Should_get_full_text_with_newlines()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("line one");
    multilineBuffer.AddLine();
    multilineBuffer.InsertText("line two");

    string fullText = multilineBuffer.GetFullText();

    fullText.ShouldBe("line one\nline two", "Full text should join lines with a single \\n");

    await Task.CompletedTask;
  }

  public static async Task Should_keep_linear_positions_consistent_with_full_text()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("first\nsecond\nthird");
    string fullText = multilineBuffer.GetFullText();

    for (int line = 0; line < multilineBuffer.LineCount; line++)
    {
      int position = multilineBuffer.CursorToPosition(new MultilineCursor(line, 0));
      if (multilineBuffer.Lines[line].Length > 0)
      {
        fullText[position].ShouldBe(multilineBuffer.Lines[line][0], $"Position of line {line} start must index its first char");
      }

      MultilineCursor roundTrippedMultilineCursor = multilineBuffer.PositionToCursor(position);
      roundTrippedMultilineCursor.ShouldBe(new MultilineCursor(line, 0), "PositionToCursor must invert CursorToPosition");
    }

    int mid = multilineBuffer.CursorToPosition(new MultilineCursor(1, 3));
    fullText[..mid].ShouldBe("first\nsec", "Prefix slice at (1,3) must end mid-second-line");

    await Task.CompletedTask;
  }

  public static async Task Should_clear_buffer()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("line one\nline two\nline three");

    multilineBuffer.Clear();

    multilineBuffer.LineCount.ShouldBe(1, "Should have one empty line");
    multilineBuffer.Lines[0].ShouldBe("", "Line should be empty");
    multilineBuffer.MultilineCursor.Line.ShouldBe(0, "Cursor at line 0");
    multilineBuffer.MultilineCursor.Column.ShouldBe(0, "Cursor at column 0");
    multilineBuffer.IsMultiline.ShouldBeFalse("Should not be multiline");

    await Task.CompletedTask;
  }

  public static async Task Should_convert_position_to_cursor()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("abc\ndefgh\nij");

    MultilineCursor c0MultilineCursor = multilineBuffer.PositionToCursor(0);
    c0MultilineCursor.Line.ShouldBe(0);
    c0MultilineCursor.Column.ShouldBe(0);

    MultilineCursor c3MultilineCursor = multilineBuffer.PositionToCursor(3);
    c3MultilineCursor.Line.ShouldBe(0);
    c3MultilineCursor.Column.ShouldBe(3);

    MultilineCursor c4MultilineCursor = multilineBuffer.PositionToCursor(4);
    c4MultilineCursor.Line.ShouldBe(1);
    c4MultilineCursor.Column.ShouldBe(0);

    MultilineCursor c9MultilineCursor = multilineBuffer.PositionToCursor(9);
    c9MultilineCursor.Line.ShouldBe(1);
    c9MultilineCursor.Column.ShouldBe(5);

    await Task.CompletedTask;
  }

  public static async Task Should_convert_cursor_to_position()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText("abc\ndefgh\nij");

    multilineBuffer.CursorToPosition(new MultilineCursor(0, 0)).ShouldBe(0);
    multilineBuffer.CursorToPosition(new MultilineCursor(0, 3)).ShouldBe(3);
    multilineBuffer.CursorToPosition(new MultilineCursor(1, 0)).ShouldBe(4);
    multilineBuffer.CursorToPosition(new MultilineCursor(1, 5)).ShouldBe(9);
    multilineBuffer.CursorToPosition(new MultilineCursor(2, 0)).ShouldBe(10);

    await Task.CompletedTask;
  }
}

}
