#region Purpose
// ReplConsoleReader partial for text selection handlers.
#endregion

#region Design
// Selection is tracked as state in SelectionState and cleared by non-shift movement or edits;
// bounds are clamped against the current buffer because history, kill, or undo can leave a stale
// selection longer than the new text. Cut writes to both the OS clipboard and the kill ring, so
// Ctrl+Y recovers it even without a clipboard tool; copy touches only the clipboard.
// Shift+movement starts or extends a selection from an anchor; unshifted movement clears it.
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
      RedrawLineWithSelection();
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
      RedrawLineWithSelection();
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
    RedrawLineWithSelection();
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
    RedrawLineWithSelection();
    return Task.CompletedTask;
  }

  internal Task HandleSelectBackwardsLineAsync()
  {
    StartOrExtendSelection();
    CursorPosition = 0;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLineWithSelection();
    return Task.CompletedTask;
  }

  internal Task HandleSelectLineAsync()
  {
    StartOrExtendSelection();
    CursorPosition = UserInput.Length;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLineWithSelection();
    return Task.CompletedTask;
  }

  internal Task HandleSelectAllAsync()
  {
    CurrentSelection.StartAt(0);
    CursorPosition = UserInput.Length;
    CurrentSelection.ExtendTo(CursorPosition);
    RedrawLineWithSelection();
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

      ClearSelection();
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

    ClearSelection();
    ResetKillTracking();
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
      ClearSelection();
    }

    SyncToMultilineBuffer();
    InputMultilineBuffer.InsertText(clipboardText);
    SyncFromMultilineBuffer();

    ResetKillTracking();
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

    ClearSelection();
    ResetKillTracking();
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

  private void ClearSelection()
  {
    CurrentSelection.Clear();
  }

  private void ClearSelectionOnMovement()
  {
    if (CurrentSelection.IsActive)
    {
      ClearSelection();
      RedrawLine();
    }
  }

  private void RedrawLineWithSelection()
  {
    int displayLength = ReplOptions.Prompt.Length + UserInput.Length;
    ClearOccupiedDisplayRows(displayLength);

    Terminal.Write(PromptFormatter.Format(ReplOptions));

    if (CurrentSelection.IsActive && CurrentSelection.IsValidFor(UserInput.Length))
    {
      int start = Math.Min(CurrentSelection.Start, UserInput.Length);
      int end = Math.Min(CurrentSelection.End, UserInput.Length);

      if (start > 0)
      {
        string before = UserInput[..start];
        if (ReplOptions.EnableColors)
          Terminal.Write(SyntaxHighlighter.Highlight(before));
        else
          Terminal.Write(before);
      }

      if (end > start)
      {
        string selected = UserInput[start..end];
        Terminal.Write($"\u001b[7m{selected}\u001b[0m");
      }

      if (end < UserInput.Length)
      {
        string after = UserInput[end..];
        if (ReplOptions.EnableColors)
          Terminal.Write(SyntaxHighlighter.Highlight(after));
        else
          Terminal.Write(after);
      }
    }
    else
    {
      if (ReplOptions.EnableColors)
      {
        Terminal.Write(SyntaxHighlighter.Highlight(UserInput));
      }
      else
      {
        Terminal.Write(UserInput);
      }
    }

    LastDrawnDisplayLength = displayLength;
    UpdateCursorPosition();
  }
}
