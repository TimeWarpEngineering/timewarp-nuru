#region Purpose
// ReplConsoleReader partial for text selection handlers.
#endregion

#region Design
// Shift+movement starts or extends a selection from an anchor. Selection bounds are clamped
// to the current buffer before slicing. Cut writes to both the OS clipboard and the kill ring,
// so Ctrl+Y recovers it even without a clipboard tool. Copy touches only the clipboard.
// Paste prefers the system clipboard and falls back to the kill ring when unavailable. An active
// selection is replaced first so the insert lands at the splice point. Clipboard text may contain
// CRLF, so it is inserted through the multiline buffer (one break per CRLF) and UserInput is
// rebuilt with single '\n' breaks. Selected text renders with ANSI inverse (ESC[7m ... ESC[0m).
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

  internal async Task HandleCopyOrCancelLineAsync()
  {
    if (CurrentSelection.IsActive)
    {
      string selectedText = CurrentSelection.GetSelectedText(UserInput);
      if (!string.IsNullOrEmpty(selectedText))
      {
        await SetClipboardTextAsync(selectedText).ConfigureAwait(false);
      }

      CurrentSelection.Clear();
      RedrawLine();
    }
    else
    {
      await HandleEscapeAsync().ConfigureAwait(false);
    }
  }

  internal async Task HandleCutAsync()
  {
    if (!CurrentSelection.IsActive)
      return;

    string selectedText = CurrentSelection.GetSelectedText(UserInput);
    if (string.IsNullOrEmpty(selectedText))
      return;

    await SetClipboardTextAsync(selectedText).ConfigureAwait(false);
    KillRing.Add(selectedText);

    SaveUndoState(isCharacterInput: false);

    (int start, int end) = CurrentSelection.GetClampedBounds(UserInput.Length);
    UserInput = UserInput[..start] + UserInput[end..];
    CursorPosition = start;

    CurrentSelection.Clear();
    RedrawLine();
  }

  internal async Task HandlePasteAsync()
  {
    string? clipboardText = await GetClipboardTextAsync().ConfigureAwait(false);

    if (string.IsNullOrEmpty(clipboardText))
    {
      clipboardText = KillRing.Yank();
    }

    if (string.IsNullOrEmpty(clipboardText))
      return;

    SaveUndoState(isCharacterInput: false);

    if (CurrentSelection.IsActive)
    {
      (int start, int end) = CurrentSelection.GetClampedBounds(UserInput.Length);
      UserInput = UserInput[..start] + UserInput[end..];
      CursorPosition = start;
      CurrentSelection.Clear();
    }

    MultilineBuffer multilineBuffer = CreateMultilineBuffer();
    multilineBuffer.InsertText(clipboardText);
    SyncFromMultilineBuffer(multilineBuffer);

    RedrawLine();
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
