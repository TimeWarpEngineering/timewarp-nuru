#region Purpose
// ReplConsoleReader partial for cursor movement handlers.
#endregion

#region Design
// - Movement ends undo character grouping and clears any selection (shift-movement is handled
//   elsewhere).
// - ForwardWord moves to the END of the word, as PSReadLine does, not to the start of the next
//   word. BackwardWord skips whitespace behind the cursor, then word characters.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleBackwardCharAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();

    if (CursorPosition > 0)
      CursorPosition--;

    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleForwardCharAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();

    if (CursorPosition < UserInput.Length)
      CursorPosition++;

    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleBackwardWordAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();

    int newPos = CursorPosition;

    while (newPos > 0 && char.IsWhiteSpace(UserInput[newPos - 1]))
      newPos--;

    while (newPos > 0 && !char.IsWhiteSpace(UserInput[newPos - 1]))
      newPos--;

    CursorPosition = newPos;

    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleForwardWordAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();

    int newPos = CursorPosition;

    while (newPos < UserInput.Length && char.IsWhiteSpace(UserInput[newPos]))
      newPos++;

    while (newPos < UserInput.Length && !char.IsWhiteSpace(UserInput[newPos]))
      newPos++;

    CursorPosition = newPos;

    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleBeginningOfLineAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();
    CursorPosition = 0;
    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleEndOfLineAsync()
  {
    EndUndoCharacterGrouping();
    ClearSelectionOnMovement();
    CursorPosition = UserInput.Length;
    UpdateCursorPosition();
    return Task.CompletedTask;
  }
}
