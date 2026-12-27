#region Purpose
// ReplConsoleReader partial for text editing handlers such as deletes.
#endregion

#region Design
// - Delete and backspace remove the selection when one exists.
// - RevertLine saves undo state and redraws the empty line.
// - KillLine, BackwardKillWord and BackwardKillLine delegate to the kill-ring implementation, so
//   deleted text can be yanked; BackwardKillWord uses word boundaries.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleBackwardDeleteCharAsync()
  {
    if (CurrentSelection.IsActive)
    {
      HandleDeleteSelectionAsync();
      return Task.CompletedTask;
    }

    if (CursorPosition > 0)
    {
      ReplLoggerMessages.BackspacePressed(Logger, CursorPosition, null);

      SaveUndoState(isCharacterInput: false);
      UserInput = UserInput[..(CursorPosition - 1)] + UserInput[CursorPosition..];
      CursorPosition--;

      ReplLoggerMessages.UserInputChanged(Logger, UserInput, CursorPosition, null);
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleDeleteCharAsync()
  {
    if (CurrentSelection.IsActive)
    {
      HandleDeleteSelectionAsync();
      return Task.CompletedTask;
    }

    if (CursorPosition < UserInput.Length)
    {
      ReplLoggerMessages.DeletePressed(Logger, CursorPosition, null);

      SaveUndoState(isCharacterInput: false);
      UserInput = UserInput[..CursorPosition] + UserInput[(CursorPosition + 1)..];

      ReplLoggerMessages.UserInputChanged(Logger, UserInput, CursorPosition, null);
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleEscapeAsync()
  {
    SaveUndoState(isCharacterInput: false);

    UserInput = string.Empty;
    CursorPosition = 0;

    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleKillLineAsync()
  {
    HandleKillLineToRingAsync();
    return Task.CompletedTask;
  }

  internal Task HandleDeleteWordBackwardAsync()
  {
    HandleBackwardKillWordAsync();
    return Task.CompletedTask;
  }

  internal Task HandleDeleteToLineStartAsync()
  {
    HandleBackwardKillInputAsync();
    return Task.CompletedTask;
  }
}
