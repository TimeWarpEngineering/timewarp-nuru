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
// the edit and back after it, and resets kill/yank tracking.
// Redraw moves to the first input row (accounting for scrolling), clears all rows, then repaints
// each row and positions the cursor.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private readonly MultilineBuffer InputMultilineBuffer = new();

  private bool IsMultilineMode => InputMultilineBuffer.IsMultiline;

  private string ContinuationPrompt => ReplOptions.ContinuationPrompt ?? ">> ";

  internal Task HandleAddLineAsync()
  {
    SaveUndoState(isCharacterInput: false);

    SyncToMultilineBuffer();

    InputMultilineBuffer.AddLine();

    SyncFromMultilineBuffer();

    PrefixSearchString = null;
    TabCompletionHandler.Reset();
    ResetKillTracking();

    RedrawMultiline();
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

  private void RedrawMultiline()
  {
    ReplLoggerMessages.LineRedrawn(Logger, UserInput, null);

    int lineCount = InputMultilineBuffer.LineCount;

    (int _, int currentTop) = Terminal.GetCursorPosition();

    int startRow = currentTop - InputMultilineBuffer.MultilineCursor.Line;
    if (startRow < 0) startRow = 0;

    for (int i = 0; i < lineCount; i++)
    {
      Terminal.SetCursorPosition(0, startRow + i);
      Terminal.Write(new string(' ', Terminal.WindowWidth));
    }

    Terminal.SetCursorPosition(0, startRow);

    for (int i = 0; i < lineCount; i++)
    {
      string linePrompt;
      if (i == 0)
        linePrompt = PromptFormatter.Format(ReplOptions);
      else
        linePrompt = ReplOptions.EnableColors ? ContinuationPrompt.WithStyle(ReplOptions.PromptColor) : ContinuationPrompt;

      Terminal.Write(linePrompt);

      string lineContent = InputMultilineBuffer.Lines[i];
      if (ReplOptions.EnableColors)
      {
        Terminal.Write(SyntaxHighlighter.Highlight(lineContent));
      }
      else
      {
        Terminal.Write(lineContent);
      }

      if (i < lineCount - 1)
      {
        Terminal.WriteLine();
      }
    }

    UpdateMultilineCursorPosition(startRow);
  }

  private void UpdateMultilineCursorPosition(int startRow)
  {
    MultilineCursor multilineCursor = InputMultilineBuffer.MultilineCursor;
    int promptLength = multilineCursor.Line == 0
      ? ReplOptions.Prompt.Length
      : ContinuationPrompt.Length;

    int row = startRow + multilineCursor.Line;
    int col = promptLength + multilineCursor.Column;

    if (col < Terminal.WindowWidth)
    {
      Terminal.SetCursorPosition(col, row);
    }
  }

  private void InitializeMultilineFromSingleLine()
  {
    if (!InputMultilineBuffer.IsMultiline)
    {
      InputMultilineBuffer.SetText(UserInput);
      MultilineCursor multilineCursor = InputMultilineBuffer.PositionToCursor(CursorPosition);
      InputMultilineBuffer.SetCursor(multilineCursor.Line, multilineCursor.Column);
    }
  }
}
