#region Purpose
// ReplConsoleReader partial for text selection handlers.
#endregion

#region Design
// Shift+movement starts or extends a selection from an anchor. Selection bounds are clamped
// to the current buffer before slicing. Copy and cut store the selection in the REPL's
// kill ring for Yank. Only cut removes the selection from the input.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleSelectBackwardCharAsync()
  {
    if (CursorPosition > 0)
    {
      StartOrExtendSelection();
      CursorPosition--;
      CurrentSelection.ExtendTo(CursorPosition);
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleSelectForwardCharAsync()
  {
    if (CursorPosition < UserInput.Length)
    {
      StartOrExtendSelection();
      CursorPosition++;
      CurrentSelection.ExtendTo(CursorPosition);
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleSelectBackwardWordAsync()
  {
    StartOrExtendSelection();

    int newPos = CursorPosition;

    while (newPos > 0 && char.IsWhiteSpace(UserInput[newPos - 1]))
      newPos--;

    while (newPos > 0 && !char.IsWhiteSpace(UserInput[newPos - 1]))
      newPos--;

    CursorPosition = newPos;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleSelectNextWordAsync()
  {
    StartOrExtendSelection();

    int newPos = CursorPosition;

    while (newPos < UserInput.Length && char.IsWhiteSpace(UserInput[newPos]))
      newPos++;

    while (newPos < UserInput.Length && !char.IsWhiteSpace(UserInput[newPos]))
      newPos++;

    CursorPosition = newPos;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleSelectBackwardsLineAsync()
  {
    StartOrExtendSelection();
    CursorPosition = 0;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleSelectLineAsync()
  {
    StartOrExtendSelection();
    CursorPosition = UserInput.Length;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleSelectAllAsync()
  {
    CurrentSelection.StartAt(0);
    CursorPosition = UserInput.Length;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleCopyOrCancelLineAsync()
  {
    if (!CurrentSelection.IsActive)
      return HandleEscapeAsync();

    KillRing.Add(CurrentSelection.GetSelectedText(UserInput));
    CurrentSelection.Clear();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleCutAsync()
  {
    string selectedText = CurrentSelection.GetSelectedText(UserInput);
    if (string.IsNullOrEmpty(selectedText))
      return Task.CompletedTask;

    KillRing.Add(selectedText);
    return HandleDeleteSelectionAsync();
  }

  internal Task HandleDeleteSelectionAsync()
  {
    if (!CurrentSelection.IsActive)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    (int start, int end) = CurrentSelection.GetClampedBounds(UserInput.Length);
    UserInput = UserInput[..start] + UserInput[end..];
    CursorPosition = start;

    CurrentSelection.Clear();
    RedrawLine();
    return Task.CompletedTask;
  }

  private void StartOrExtendSelection()
  {
    if (!CurrentSelection.IsActive && CurrentSelection.Anchor < 0)
    {
      CurrentSelection.StartAt(CursorPosition);
    }
  }
}
