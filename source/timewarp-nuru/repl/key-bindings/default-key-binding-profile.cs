#region Purpose
// Default PSReadLine-compatible key binding profile shipped with Nuru.
#endregion

#region Design
// Linux reports Ctrl+_ as Ctrl+D7 and Ctrl+J as Ctrl+Enter. Alt+P/N jump to the first/newest
// history positions and Alt+M shows completions. Keep OEM aliases for terminals that emit them.
// Mirrors PSReadLine's function set, plus Emacs-style Ctrl aliases for the same functions, so users
// coming from PowerShell get familiar behavior. Enter submits; Shift+Enter inserts a line
// break instead of submitting. This is the profile a REPL uses unless configuration selects another.
// Oem7 is the quote key. Alt+M shows completions even when Alt+quote has no key code.
// Ctrl+M and Ctrl+J are exit keys with Enter because terminals deliver them as Enter and newline.
// Ctrl+H is an alternative backspace.
#endregion

namespace TimeWarp.Nuru;

public sealed class DefaultKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Default";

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

      [(ConsoleKey.LeftArrow, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardCharAsync,
      [(ConsoleKey.B, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.None)] = replConsoleReader.HandleForwardCharAsync,
      [(ConsoleKey.F, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardWordAsync,
      [(ConsoleKey.B, ConsoleModifiers.Alt)] = replConsoleReader.HandleBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardWordAsync,
      [(ConsoleKey.F, ConsoleModifiers.Alt)] = replConsoleReader.HandleForwardWordAsync,

      [(ConsoleKey.Home, ConsoleModifiers.None)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.A, ConsoleModifiers.Control)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.None)] = replConsoleReader.HandleEndOfLineAsync,
      [(ConsoleKey.E, ConsoleModifiers.Control)] = replConsoleReader.HandleEndOfLineAsync,

      [(ConsoleKey.UpArrow, ConsoleModifiers.None)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.P, ConsoleModifiers.Control)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.DownArrow, ConsoleModifiers.None)] = replConsoleReader.HandleNextHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Control)] = replConsoleReader.HandleNextHistoryAsync,

      [(ConsoleKey.OemComma, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.P, ConsoleModifiers.Alt)] = replConsoleReader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.OemPeriod, ConsoleModifiers.Alt | ConsoleModifiers.Shift)] = replConsoleReader.HandleEndOfHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Alt)] = replConsoleReader.HandleEndOfHistoryAsync,

      [(ConsoleKey.F8, ConsoleModifiers.None)] = replConsoleReader.HandleHistorySearchBackwardAsync,
      [(ConsoleKey.F8, ConsoleModifiers.Shift)] = replConsoleReader.HandleHistorySearchForwardAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = replConsoleReader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = replConsoleReader.HandleDeleteCharAsync,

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

      [(ConsoleKey.Z, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleRedoAsync,
      [(ConsoleKey.OemMinus, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.D7, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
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

      [(ConsoleKey.D, ConsoleModifiers.Control)] = replConsoleReader.HandleDeleteCharOrExitAsync,
      [(ConsoleKey.L, ConsoleModifiers.Control)] = replConsoleReader.HandleClearScreenAsync,
      [(ConsoleKey.H, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardDeleteCharAsync,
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
