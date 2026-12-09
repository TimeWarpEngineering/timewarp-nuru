#region Purpose
// ReplConsoleReader partial for undo and redo handlers.
#endregion

#region Design
// Undo state is snapshotted before each edit; consecutive character inserts are grouped into one
// undo unit, and movement commands end the group via EndUndoCharacterGrouping. RevertLine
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
      ClearSelection();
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
      ClearSelection();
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

    ClearSelection();
    UserInput = initialStateUndoUnit.Text;
    CursorPosition = initialStateUndoUnit.CursorPosition;
    RedrawLine();
    return Task.CompletedTask;
  }

  private void SaveUndoState(bool isCharacterInput = false)
  {
    UndoStack.SaveState(UserInput, CursorPosition, isCharacterInput);
  }

  private void EndUndoCharacterGrouping()
  {
    UndoStack.EndCharacterGrouping();
  }
}
