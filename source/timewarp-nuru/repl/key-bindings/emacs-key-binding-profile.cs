#region Purpose
// Emacs/GNU Readline-style key binding profile built on Ctrl-based navigation.
#endregion

#region Design
// Linux reports Ctrl+_ as Ctrl+D7 and Ctrl+J as Ctrl+Enter. Alt+P/N jump to the first/newest
// history positions and Alt+M shows completions. Keep OEM aliases for terminals that emit them.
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

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader)
  {
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    return new Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>>
    {
      [(ConsoleKey.Enter, ConsoleModifiers.None)] = replConsoleReader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Shift)] = replConsoleReader.HandleAddLineAsync,

      [(ConsoleKey.Tab, ConsoleModifiers.None)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: false),
      [(ConsoleKey.Tab, ConsoleModifiers.Shift)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: true),
      [(ConsoleKey.Oem7, ConsoleModifiers.Alt)] = replConsoleReader.HandlePossibleCompletionsAsync,
      [(ConsoleKey.M, ConsoleModifiers.Alt)] = replConsoleReader.HandlePossibleCompletionsAsync,

      [(ConsoleKey.F, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardCharAsync,
      [(ConsoleKey.B, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardCharAsync,

      [(ConsoleKey.F, ConsoleModifiers.Alt)] = replConsoleReader.HandleForwardWordAsync,
      [(ConsoleKey.B, ConsoleModifiers.Alt)] = replConsoleReader.HandleBackwardWordAsync,

      [(ConsoleKey.A, ConsoleModifiers.Control)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.E, ConsoleModifiers.Control)] = replConsoleReader.HandleEndOfLineAsync,

      [(ConsoleKey.P, ConsoleModifiers.Control)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Control)] = replConsoleReader.HandleNextHistoryAsync,

      [(ConsoleKey.OemComma, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.P, ConsoleModifiers.Alt)] = replConsoleReader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.OemPeriod, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleEndOfHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Alt)] = replConsoleReader.HandleEndOfHistoryAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = replConsoleReader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.H, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = replConsoleReader.HandleDeleteCharAsync,
      [(ConsoleKey.D, ConsoleModifiers.Control)] = replConsoleReader.HandleDeleteCharOrExitAsync,

      [(ConsoleKey.K, ConsoleModifiers.Control)] = replConsoleReader.HandleKillLineAsync,
      [(ConsoleKey.U, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardKillInputAsync,
      [(ConsoleKey.W, ConsoleModifiers.Control)] = replConsoleReader.HandleUnixWordRuboutAsync,
      [(ConsoleKey.D, ConsoleModifiers.Alt)] = replConsoleReader.HandleKillWordAsync,
      [(ConsoleKey.Backspace, ConsoleModifiers.Alt)] = replConsoleReader.HandleBackwardKillWordAsync,

      [(ConsoleKey.Y, ConsoleModifiers.Control)] = replConsoleReader.HandleYankAsync,
      [(ConsoleKey.Y, ConsoleModifiers.Alt)] = replConsoleReader.HandleYankPopAsync,

      [(ConsoleKey.OemPeriod, ConsoleModifiers.Alt)] = replConsoleReader.HandleYankLastArgAsync,
      [(ConsoleKey.OemMinus, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleYankLastArgAsync,
      [(ConsoleKey.Y, ConsoleModifiers.Alt | ConsoleModifiers.Control)] = replConsoleReader.HandleYankNthArgAsync,

      [(ConsoleKey.D0, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(0); return Task.CompletedTask; },
      [(ConsoleKey.D1, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(1); return Task.CompletedTask; },
      [(ConsoleKey.D2, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(2); return Task.CompletedTask; },
      [(ConsoleKey.D3, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(3); return Task.CompletedTask; },
      [(ConsoleKey.D4, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(4); return Task.CompletedTask; },
      [(ConsoleKey.D5, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(5); return Task.CompletedTask; },
      [(ConsoleKey.D6, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(6); return Task.CompletedTask; },
      [(ConsoleKey.D7, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(7); return Task.CompletedTask; },
      [(ConsoleKey.D8, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(8); return Task.CompletedTask; },
      [(ConsoleKey.D9, ConsoleModifiers.Alt)] = () => { replConsoleReader.HandleDigitArgument(9); return Task.CompletedTask; },

      [(ConsoleKey.U, ConsoleModifiers.Alt)] = replConsoleReader.HandleUpcaseWordAsync,
      [(ConsoleKey.L, ConsoleModifiers.Alt)] = replConsoleReader.HandleDowncaseWordAsync,
      [(ConsoleKey.C, ConsoleModifiers.Alt)] = replConsoleReader.HandleCapitalizeWordAsync,

      [(ConsoleKey.T, ConsoleModifiers.Control)] = replConsoleReader.HandleSwapCharactersAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardDeleteWordAsync,

      [(ConsoleKey.OemMinus, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.D7, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleRedoAsync,
      [(ConsoleKey.R, ConsoleModifiers.Alt)] = replConsoleReader.HandleRevertLineAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectForwardCharAsync,
      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectNextWordAsync,
      [(ConsoleKey.B, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.F, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectNextWordAsync,
      [(ConsoleKey.Home, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardsLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectLineAsync,
      [(ConsoleKey.A, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectAllAsync,

      [(ConsoleKey.C, ConsoleModifiers.Control)] = replConsoleReader.HandleCopyOrCancelLineAsync,
      [(ConsoleKey.X, ConsoleModifiers.Control)] = replConsoleReader.HandleCutAsync,
      [(ConsoleKey.V, ConsoleModifiers.Control)] = replConsoleReader.HandlePasteAsync,

      [(ConsoleKey.L, ConsoleModifiers.Control)] = replConsoleReader.HandleClearScreenAsync,

      [(ConsoleKey.Insert, ConsoleModifiers.None)] = replConsoleReader.HandleToggleInsertModeAsync,

      [(ConsoleKey.M, ConsoleModifiers.Control)] = replConsoleReader.HandleEnterAsync,
      [(ConsoleKey.J, ConsoleModifiers.Control)] = replConsoleReader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Control)] = replConsoleReader.HandleEnterAsync,

      [(ConsoleKey.Escape, ConsoleModifiers.None)] = replConsoleReader.HandleEscapeAsync,
    };
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None),
    (ConsoleKey.M, ConsoleModifiers.Control),
    (ConsoleKey.J, ConsoleModifiers.Control),
    (ConsoleKey.Enter, ConsoleModifiers.Control),
  ];
}
