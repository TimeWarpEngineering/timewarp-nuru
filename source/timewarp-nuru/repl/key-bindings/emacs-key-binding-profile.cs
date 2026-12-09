#region Purpose
// Emacs/GNU Readline-style key binding profile built on Ctrl-based navigation.
#endregion

#region Design
// Follows GNU Readline conventions: Ctrl+A/E/B/F navigation, Ctrl+K/U/W kill operations. Ctrl+D
// deletes a character or, on an empty line, signals EOF through the reader's exit flag rather than
// through exit-key membership. Ctrl+M and Ctrl+J are exit keys because terminals deliver them as
// Enter and newline.
// Arrow keys are intentionally omitted to keep pure Emacs/readline conventions; a custom profile
// can add them for a hybrid. Ctrl+Z and Ctrl+_ both undo (Ctrl+_ is the canonical Emacs chord).
// Ctrl+H is backspace; Alt+. and Alt+_ yank the last argument.
#endregion

namespace TimeWarp.Nuru;

public sealed class EmacsKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Emacs";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader reader)
  {
    ArgumentNullException.ThrowIfNull(reader);

    return new Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>>
    {
      [(ConsoleKey.Enter, ConsoleModifiers.None)] = reader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Shift)] = reader.HandleAddLineAsync,

      [(ConsoleKey.Tab, ConsoleModifiers.None)] = () => reader.HandleTabCompletionAsync(reverse: false),
      [(ConsoleKey.Tab, ConsoleModifiers.Shift)] = () => reader.HandleTabCompletionAsync(reverse: true),
      [(ConsoleKey.Oem7, ConsoleModifiers.Alt)] = reader.HandlePossibleCompletionsAsync,

      [(ConsoleKey.F, ConsoleModifiers.Control)] = reader.HandleForwardCharAsync,
      [(ConsoleKey.B, ConsoleModifiers.Control)] = reader.HandleBackwardCharAsync,

      [(ConsoleKey.F, ConsoleModifiers.Alt)] = reader.HandleForwardWordAsync,
      [(ConsoleKey.B, ConsoleModifiers.Alt)] = reader.HandleBackwardWordAsync,

      [(ConsoleKey.A, ConsoleModifiers.Control)] = reader.HandleBeginningOfLineAsync,
      [(ConsoleKey.E, ConsoleModifiers.Control)] = reader.HandleEndOfLineAsync,

      [(ConsoleKey.P, ConsoleModifiers.Control)] = reader.HandlePreviousHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Control)] = reader.HandleNextHistoryAsync,

      [(ConsoleKey.OemComma, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = reader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.OemPeriod, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = reader.HandleEndOfHistoryAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = reader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = reader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = reader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.H, ConsoleModifiers.Control)] = reader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = reader.HandleDeleteCharAsync,
      [(ConsoleKey.D, ConsoleModifiers.Control)] = reader.HandleDeleteCharOrExitAsync,

      [(ConsoleKey.K, ConsoleModifiers.Control)] = reader.HandleKillLineAsync,
      [(ConsoleKey.U, ConsoleModifiers.Control)] = reader.HandleBackwardKillInputAsync,
      [(ConsoleKey.W, ConsoleModifiers.Control)] = reader.HandleUnixWordRuboutAsync,
      [(ConsoleKey.D, ConsoleModifiers.Alt)] = reader.HandleKillWordAsync,
      [(ConsoleKey.Backspace, ConsoleModifiers.Alt)] = reader.HandleBackwardKillWordAsync,

      [(ConsoleKey.Y, ConsoleModifiers.Control)] = reader.HandleYankAsync,
      [(ConsoleKey.Y, ConsoleModifiers.Alt)] = reader.HandleYankPopAsync,

      [(ConsoleKey.OemPeriod, ConsoleModifiers.Alt)] = reader.HandleYankLastArgAsync,
      [(ConsoleKey.OemMinus, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = reader.HandleYankLastArgAsync,
      [(ConsoleKey.Y, ConsoleModifiers.Alt | ConsoleModifiers.Control)] = reader.HandleYankNthArgAsync,

      [(ConsoleKey.D0, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(0); return Task.CompletedTask; },
      [(ConsoleKey.D1, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(1); return Task.CompletedTask; },
      [(ConsoleKey.D2, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(2); return Task.CompletedTask; },
      [(ConsoleKey.D3, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(3); return Task.CompletedTask; },
      [(ConsoleKey.D4, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(4); return Task.CompletedTask; },
      [(ConsoleKey.D5, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(5); return Task.CompletedTask; },
      [(ConsoleKey.D6, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(6); return Task.CompletedTask; },
      [(ConsoleKey.D7, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(7); return Task.CompletedTask; },
      [(ConsoleKey.D8, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(8); return Task.CompletedTask; },
      [(ConsoleKey.D9, ConsoleModifiers.Alt)] = () => { reader.HandleDigitArgument(9); return Task.CompletedTask; },

      [(ConsoleKey.U, ConsoleModifiers.Alt)] = reader.HandleUpcaseWordAsync,
      [(ConsoleKey.L, ConsoleModifiers.Alt)] = reader.HandleDowncaseWordAsync,
      [(ConsoleKey.C, ConsoleModifiers.Alt)] = reader.HandleCapitalizeWordAsync,

      [(ConsoleKey.T, ConsoleModifiers.Control)] = reader.HandleSwapCharactersAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.Control)] = reader.HandleBackwardDeleteWordAsync,

      [(ConsoleKey.OemMinus, ConsoleModifiers.Control)] = reader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control)] = reader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleRedoAsync,
      [(ConsoleKey.R, ConsoleModifiers.Alt)] = reader.HandleRevertLineAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Shift)] = reader.HandleSelectBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Shift)] = reader.HandleSelectForwardCharAsync,
      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleSelectNextWordAsync,
      [(ConsoleKey.B, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = reader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.F, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = reader.HandleSelectNextWordAsync,
      [(ConsoleKey.Home, ConsoleModifiers.Shift)] = reader.HandleSelectBackwardsLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.Shift)] = reader.HandleSelectLineAsync,
      [(ConsoleKey.A, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleSelectAllAsync,

      [(ConsoleKey.C, ConsoleModifiers.Control)] = reader.HandleCopyOrCancelLineAsync,
      [(ConsoleKey.X, ConsoleModifiers.Control)] = reader.HandleCutAsync,
      [(ConsoleKey.V, ConsoleModifiers.Control)] = reader.HandlePasteAsync,

      [(ConsoleKey.L, ConsoleModifiers.Control)] = reader.HandleClearScreenAsync,

      [(ConsoleKey.Insert, ConsoleModifiers.None)] = reader.HandleToggleInsertModeAsync,

      [(ConsoleKey.M, ConsoleModifiers.Control)] = reader.HandleEnterAsync,
      [(ConsoleKey.J, ConsoleModifiers.Control)] = reader.HandleEnterAsync,

      [(ConsoleKey.Escape, ConsoleModifiers.None)] = reader.HandleEscapeAsync,
    };
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None),
    (ConsoleKey.M, ConsoleModifiers.Control),
    (ConsoleKey.J, ConsoleModifiers.Control),
  ];
}
