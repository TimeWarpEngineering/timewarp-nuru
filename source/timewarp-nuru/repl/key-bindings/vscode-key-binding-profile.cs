#region Purpose
// Key binding profile following Visual Studio Code and modern IDE editing conventions.
#endregion

#region Design
// Maps IDE conventions onto the console editor: Ctrl+A selects all, where Default and Emacs use it
// for beginning of line. Ctrl+D is deliberately omitted as EOF because IDE terminals do not use it
// that way; Enter is the only accept-line chord.
// Windows-style editor conventions: arrows with modifiers, Ctrl+C/X/V clipboard, Ctrl+Z and
// Ctrl+Shift+Z undo/redo. Home/End and Ctrl+Home/End move within the line and the history.
#endregion

#region Open Questions
// Ctrl+K (delete to end) and Ctrl+Backspace (delete word backward) need additional reader handlers
// before they can be bound.
#endregion

namespace TimeWarp.Nuru;

public sealed class VSCodeKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "VSCode";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader)
  {
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    return new Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>>
    {
      [(ConsoleKey.Enter, ConsoleModifiers.None)] = replConsoleReader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Shift)] = replConsoleReader.HandleAddLineAsync,

      [(ConsoleKey.Tab, ConsoleModifiers.None)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: false),
      [(ConsoleKey.Tab, ConsoleModifiers.Shift)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: true),

      [(ConsoleKey.LeftArrow, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.None)] = replConsoleReader.HandleForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardWordAsync,

      [(ConsoleKey.Home, ConsoleModifiers.None)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.None)] = replConsoleReader.HandleEndOfLineAsync,

      [(ConsoleKey.Home, ConsoleModifiers.Control)] = replConsoleReader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.End, ConsoleModifiers.Control)] = replConsoleReader.HandleEndOfHistoryAsync,

      [(ConsoleKey.UpArrow, ConsoleModifiers.None)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.DownArrow, ConsoleModifiers.None)] = replConsoleReader.HandleNextHistoryAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = replConsoleReader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = replConsoleReader.HandleDeleteCharAsync,

      [(ConsoleKey.K, ConsoleModifiers.Control)] = replConsoleReader.HandleKillLineAsync,
      [(ConsoleKey.Backspace, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardKillWordAsync,
      [(ConsoleKey.U, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardKillInputAsync,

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

      [(ConsoleKey.Z, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleRedoAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectNextWordAsync,

      [(ConsoleKey.Home, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardsLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectLineAsync,
      [(ConsoleKey.A, ConsoleModifiers.Control)] = replConsoleReader.HandleSelectAllAsync,

      [(ConsoleKey.C, ConsoleModifiers.Control)] = replConsoleReader.HandleCopyOrCancelLineAsync,
      [(ConsoleKey.X, ConsoleModifiers.Control)] = replConsoleReader.HandleCutAsync,
      [(ConsoleKey.V, ConsoleModifiers.Control)] = replConsoleReader.HandlePasteAsync,

      [(ConsoleKey.L, ConsoleModifiers.Control)] = replConsoleReader.HandleClearScreenAsync,

      [(ConsoleKey.Insert, ConsoleModifiers.None)] = replConsoleReader.HandleToggleInsertModeAsync,

      [(ConsoleKey.Escape, ConsoleModifiers.None)] = replConsoleReader.HandleEscapeAsync,
    };
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None)
  ];
}
