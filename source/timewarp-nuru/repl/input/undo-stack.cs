#region Purpose
// Undo/redo stacks for the REPL line editor, with PSReadLine-style character grouping.
#endregion

#region Design
// Two Stack<UndoUnit>s; a new edit clears the redo stack. Consecutive character
// insertions collapse into one undo unit (IsGroupingCharacters) so Ctrl+Z undoes a
// typed word, not one char at a time. TrimToCapacity must preserve stack ORDER:
// Stack enumeration is newest-first, so trim reverses once to drop the oldest and
// pushes back oldest-first — a second reverse before pushing inverts undo history.
// Space, punctuation or non-character commands start a new undo group. Character grouping saves
// state once at the group start. Redo stack is cleared by any new edit. Capacity is bounded and
// the oldest entries are dropped first. SetInitialState/GetInitialState back RevertLine.
#endregion

namespace TimeWarp.Nuru;

internal readonly record struct UndoUnit(string Text, int CursorPosition);

internal sealed class UndoStack
{
  private readonly Stack<UndoUnit> UndoHistory = new();
  private readonly Stack<UndoUnit> RedoHistory = new();
  private readonly int MaxCapacity;
  private bool IsGroupingCharacters;
  private string InitialText = string.Empty;
  private int InitialCursorPosition;

  public UndoStack(int maxCapacity = 100)
  {
    MaxCapacity = maxCapacity;
  }

  public int UndoCount => UndoHistory.Count;

  public int RedoCount => RedoHistory.Count;

  public bool CanUndo => UndoHistory.Count > 0;

  public bool CanRedo => RedoHistory.Count > 0;

  public void SetInitialState(string text, int cursorPosition)
  {
    InitialText = text;
    InitialCursorPosition = cursorPosition;
  }

  public UndoUnit GetInitialState() => new(InitialText, InitialCursorPosition);

  public void SaveState(string text, int cursorPosition, bool isCharacterInput = false)
  {
    if (isCharacterInput && IsGroupingCharacters)
    {
      return;
    }

    if (isCharacterInput && !IsGroupingCharacters)
    {
      IsGroupingCharacters = true;
    }
    else
    {
      IsGroupingCharacters = false;
    }

    UndoHistory.Push(new UndoUnit(text, cursorPosition));

    RedoHistory.Clear();

    TrimToCapacity();
  }

  public void EndCharacterGrouping()
  {
    IsGroupingCharacters = false;
  }

  public UndoUnit? Undo(string currentText, int currentCursorPosition)
  {
    if (!CanUndo)
      return null;

    IsGroupingCharacters = false;

    RedoHistory.Push(new UndoUnit(currentText, currentCursorPosition));

    return UndoHistory.Pop();
  }

  public UndoUnit? Redo(string currentText, int currentCursorPosition)
  {
    if (!CanRedo)
      return null;

    UndoHistory.Push(new UndoUnit(currentText, currentCursorPosition));

    return RedoHistory.Pop();
  }

  public void Clear()
  {
    UndoHistory.Clear();
    RedoHistory.Clear();
    IsGroupingCharacters = false;
    InitialText = string.Empty;
    InitialCursorPosition = 0;
  }

  private void TrimToCapacity()
  {
    if (UndoHistory.Count > MaxCapacity)
    {
      List<UndoUnit> items = [.. UndoHistory];
      items.Reverse();
      while (items.Count > MaxCapacity)
      {
        items.RemoveAt(0);
      }

      UndoHistory.Clear();
      foreach (UndoUnit itemUndoUnit in items)
      {
        UndoHistory.Push(itemUndoUnit);
      }
    }
  }
}
