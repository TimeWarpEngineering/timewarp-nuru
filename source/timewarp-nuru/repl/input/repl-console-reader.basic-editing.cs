#region Purpose
// ReplConsoleReader partial for basic editing handlers: delete-or-exit, clear screen, insert/overwrite
// toggle.
#endregion

#region Design
// - Handlers follow PSReadLine semantics. DeleteCharOrExit is the Unix/bash Ctrl+D: delete the
//   selection if any, else the character at the cursor, and signal exit only when the line is
//   empty. ClearScreen uses ANSI clear + cursor home, then redraws the prompt.
// - ToggleInsertMode only flips the overwrite flag read by HandleCharacter; no cursor-shape change
//   because that is terminal-dependent.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private bool IsOverwriteMode;

  internal Task HandleDeleteCharOrExitAsync()
  {
    if (string.IsNullOrEmpty(UserInput))
    {
      ShouldExitRepl = true;
      return Task.CompletedTask;
    }

    if (CurrentSelection.IsActive)
    {
      HandleDeleteSelectionAsync();
      return Task.CompletedTask;
    }

    if (CursorPosition < UserInput.Length)
    {
      SaveUndoState(isCharacterInput: false);
      UserInput = UserInput[..CursorPosition] + UserInput[(CursorPosition + 1)..];
      TabCompletionHandler.Reset();
      ResetKillTracking();
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleClearScreenAsync()
  {
    Terminal.Write("\u001b[2J\u001b[H");
    Terminal.SetCursorPosition(0, 0);
    InputStartRow = 0;
    LastCursorVisualIndex = 0;
    LastDrawnDisplayLength = 0;

    WriteSingleLinePromptAndInput();
    LastDrawnDisplayLength = ReplOptions.Prompt.Length + UserInput.Length;
    UpdateCursorPosition();
    return Task.CompletedTask;
  }

  internal Task HandleToggleInsertModeAsync()
  {
    IsOverwriteMode = !IsOverwriteMode;

    return Task.CompletedTask;
  }
}
