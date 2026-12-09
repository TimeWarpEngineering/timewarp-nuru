#region Purpose
// ReplConsoleReader partial for text editing handlers such as deletes.
#endregion

#region Design
// - Delete and backspace delete the selection instead of a character when one exists; they reset
//   completion cycling and are not kill commands, so kill tracking is reset.
// - RevertLine clears the selection before the text so indices stay valid, saves undo state, and
//   clears completion, prefix-search and kill tracking before redrawing the empty line.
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
      TabCompletionHandler.Reset();
      ResetKillTracking();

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
      TabCompletionHandler.Reset();
      ResetKillTracking();

      ReplLoggerMessages.UserInputChanged(Logger, UserInput, CursorPosition, null);
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleEscapeAsync()
  {
    TabCompletionHandler.Reset();

    CurrentSelection.Clear();

    SaveUndoState(isCharacterInput: false);

    UserInput = string.Empty;
    CursorPosition = 0;

    PrefixSearchString = null;

    ResetKillTracking();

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
