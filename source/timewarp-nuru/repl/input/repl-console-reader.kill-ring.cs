#region Purpose
// ReplConsoleReader partial for Emacs-style kill and yank handlers.
#endregion

#region Design
// Kill commands append to the previous ring entry when run consecutively (backward kills prepend),
// via LastCommandWasKill. YankPop is valid only directly after Yank or YankPop and replaces the
// span recorded in LastYankStart/LastYankLength. Word kills use letter/digit/underscore word
// boundaries; UnixWordRubout uses whitespace boundaries.
// Every kill and yank saves undo state first, so each is undoable. Resetting kill tracking also
// resets yank-arg tracking. Word kills skip non-word characters first, then the word itself;
// UnixWordRubout skips whitespace, then non-whitespace.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleKillLineToRingAsync()
  {
    if (CursorPosition >= UserInput.Length)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    string killedText = UserInput[CursorPosition..];

    if (LastCommandWasKill)
    {
      KillRing.AppendToLast(killedText, prepend: false);
    }
    else
    {
      KillRing.Add(killedText);
    }

    UserInput = UserInput[..CursorPosition];
    LastCommandWasKill = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleBackwardKillInputAsync()
  {
    if (CursorPosition == 0)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    string killedText = UserInput[..CursorPosition];

    if (LastCommandWasKill)
    {
      KillRing.AppendToLast(killedText, prepend: true);
    }
    else
    {
      KillRing.Add(killedText);
    }

    UserInput = UserInput[CursorPosition..];
    CursorPosition = 0;
    LastCommandWasKill = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleUnixWordRuboutAsync()
  {
    if (CursorPosition == 0)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    int startPos = CursorPosition;

    while (CursorPosition > 0 && char.IsWhiteSpace(UserInput[CursorPosition - 1]))
      CursorPosition--;

    while (CursorPosition > 0 && !char.IsWhiteSpace(UserInput[CursorPosition - 1]))
      CursorPosition--;

    string killedText = UserInput[CursorPosition..startPos];

    if (LastCommandWasKill)
    {
      KillRing.AppendToLast(killedText, prepend: true);
    }
    else
    {
      KillRing.Add(killedText);
    }

    UserInput = UserInput[..CursorPosition] + UserInput[startPos..];
    LastCommandWasKill = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleKillWordAsync()
  {
    if (CursorPosition >= UserInput.Length)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    int startPos = CursorPosition;

    while (CursorPosition < UserInput.Length && !IsWordChar(UserInput[CursorPosition]))
      CursorPosition++;

    while (CursorPosition < UserInput.Length && IsWordChar(UserInput[CursorPosition]))
      CursorPosition++;

    string killedText = UserInput[startPos..CursorPosition];

    if (LastCommandWasKill)
    {
      KillRing.AppendToLast(killedText, prepend: false);
    }
    else
    {
      KillRing.Add(killedText);
    }

    UserInput = UserInput[..startPos] + UserInput[CursorPosition..];
    CursorPosition = startPos;
    LastCommandWasKill = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleBackwardKillWordAsync()
  {
    if (CursorPosition == 0)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    int endPos = CursorPosition;

    while (CursorPosition > 0 && !IsWordChar(UserInput[CursorPosition - 1]))
      CursorPosition--;

    while (CursorPosition > 0 && IsWordChar(UserInput[CursorPosition - 1]))
      CursorPosition--;

    string killedText = UserInput[CursorPosition..endPos];

    if (LastCommandWasKill)
    {
      KillRing.AppendToLast(killedText, prepend: true);
    }
    else
    {
      KillRing.Add(killedText);
    }

    UserInput = UserInput[..CursorPosition] + UserInput[endPos..];
    LastCommandWasKill = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleYankAsync()
  {
    string? text = KillRing.Yank();
    if (text is null)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    LastYankStart = CursorPosition;
    LastYankLength = text.Length;

    UserInput = UserInput[..CursorPosition] + text + UserInput[CursorPosition..];
    CursorPosition += text.Length;
    LastCommandWasKill = false;
    LastCommandWasYank = true;
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleYankPopAsync()
  {
    if (!LastCommandWasYank || !KillRing.CanYankPop)
      return Task.CompletedTask;

    string? text = KillRing.YankPop();
    if (text is null)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    int removeStart = LastYankStart;
    int removeEnd = removeStart + LastYankLength;
    UserInput = UserInput[..removeStart] + UserInput[removeEnd..];

    UserInput = UserInput[..removeStart] + text + UserInput[removeStart..];
    CursorPosition = removeStart + text.Length;

    LastYankLength = text.Length;
    LastCommandWasYank = true;

    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

  private void ResetKillTracking()
  {
    LastCommandWasKill = false;
    LastCommandWasYank = false;
    KillRing.ResetYankPosition();
    ResetYankArgTracking();
  }
}
