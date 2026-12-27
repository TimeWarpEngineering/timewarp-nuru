#region Purpose
// Add a line at the cursor and share multiline editing with clipboard paste.
#endregion

#region Design
// Each edit starts from UserInput and CursorPosition. AddLine moves the text after the
// cursor to the next line. Copy the edited text and cursor back before DrawInput renders
// the primary and continuation prompts.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private string ContinuationPrompt => ReplOptions.ContinuationPrompt ?? ">> ";

  internal Task HandleAddLineAsync()
  {
    SaveUndoState(isCharacterInput: false);

    MultilineBuffer multilineBuffer = CreateMultilineBuffer();
    multilineBuffer.AddLine();
    SyncFromMultilineBuffer(multilineBuffer);

    RedrawLine();
    return Task.CompletedTask;
  }

  private void SyncFromMultilineBuffer(MultilineBuffer multilineBuffer)
  {
    UserInput = multilineBuffer.GetFullText();
    CursorPosition = multilineBuffer.CursorToPosition(multilineBuffer.MultilineCursor);
  }

  private MultilineBuffer CreateMultilineBuffer()
  {
    MultilineBuffer multilineBuffer = new();
    multilineBuffer.SetText(UserInput);
    if (UserInput.Length > 0)
    {
      MultilineCursor multilineCursor = multilineBuffer.PositionToCursor(CursorPosition);
      multilineBuffer.SetCursor(multilineCursor.Line, multilineCursor.Column);
    }

    return multilineBuffer;
  }
}
