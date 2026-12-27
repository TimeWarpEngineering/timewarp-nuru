#region Purpose
// ReplConsoleReader partial for multiline editing and rendering with a continuation prompt.
#endregion

#region Design
// Single-line input stays on a cheap path; a MultilineBuffer takes over only when a newline is added
// or recalled from history. UserInput mirrors the buffer joined with '\n' (one char per break) so
// CursorPosition indexes both consistently regardless of platform newline.
// Redraw clears and repaints every input row; the first row uses the primary prompt and the rest
// use ContinuationPrompt (default ">> ").
// AddLine splits the current line at the cursor: text after it moves to a new line and the cursor
// lands at the start of that line. It saves undo state, syncs UserInput into the buffer before
// the edit and back after it.
// Redraw moves to the first input row (accounting for scrolling), clears all rows, then repaints
// each row and positions the cursor.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private readonly MultilineBuffer InputMultilineBuffer = new();

  private string ContinuationPrompt => ReplOptions.ContinuationPrompt ?? ">> ";

  internal Task HandleAddLineAsync()
  {
    SaveUndoState(isCharacterInput: false);

    SyncToMultilineBuffer();

    InputMultilineBuffer.AddLine();

    SyncFromMultilineBuffer();

    RedrawLine();
    return Task.CompletedTask;
  }

  private void SyncFromMultilineBuffer()
  {
    UserInput = InputMultilineBuffer.GetFullText();
    CursorPosition = InputMultilineBuffer.CursorToPosition(InputMultilineBuffer.MultilineCursor);
  }

  private void SyncToMultilineBuffer()
  {
    InputMultilineBuffer.SetText(UserInput);
    if (UserInput.Length > 0)
    {
      MultilineCursor multilineCursor = InputMultilineBuffer.PositionToCursor(CursorPosition);
      InputMultilineBuffer.SetCursor(multilineCursor.Line, multilineCursor.Column);
    }
  }
}
