#region Purpose
// ReplConsoleReader partial for undo and redo handlers.
#endregion

#region Design
// Undo state is snapshotted before each edit; consecutive character inserts are grouped into one
// undo unit, and dispatch ends the group on other commands. RevertLine
// restores the initial state captured at ReadLineAsync start but saves the current state first,
// so reverting is itself undoable.
// Undo/redo restore text and cursor together from the undo stack.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleUndoAsync()
  {
    UndoUnit? undoUnit = UndoStack.Undo(UserInput, CursorPosition);
    if (undoUnit.HasValue)
    {
      UserInput = undoUnit.Value.Text;
      CursorPosition = undoUnit.Value.CursorPosition;
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleRedoAsync()
  {
    UndoUnit? redoUndoUnit = UndoStack.Redo(UserInput, CursorPosition);
    if (redoUndoUnit.HasValue)
    {
      UserInput = redoUndoUnit.Value.Text;
      CursorPosition = redoUndoUnit.Value.CursorPosition;
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleRevertLineAsync()
  {
    UndoUnit initialStateUndoUnit = UndoStack.GetInitialState();

    UndoStack.SaveState(UserInput, CursorPosition, isCharacterInput: false);

    UserInput = initialStateUndoUnit.Text;
    CursorPosition = initialStateUndoUnit.CursorPosition;
    RedrawLine();
    return Task.CompletedTask;
  }

  private void SaveUndoState(bool isCharacterInput = false)
  {
    UndoStack.SaveState(UserInput, CursorPosition, isCharacterInput);
  }
}
