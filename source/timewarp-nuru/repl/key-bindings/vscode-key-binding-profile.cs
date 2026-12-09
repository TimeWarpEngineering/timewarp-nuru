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

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader reader)
  {
    ArgumentNullException.ThrowIfNull(reader);

    return new Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>>
    {
      [(ConsoleKey.Enter, ConsoleModifiers.None)] = reader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Shift)] = reader.HandleAddLineAsync,

      [(ConsoleKey.Tab, ConsoleModifiers.None)] = () => reader.HandleTabCompletionAsync(reverse: false),
      [(ConsoleKey.Tab, ConsoleModifiers.Shift)] = () => reader.HandleTabCompletionAsync(reverse: true),

      [(ConsoleKey.LeftArrow, ConsoleModifiers.None)] = reader.HandleBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.None)] = reader.HandleForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control)] = reader.HandleBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control)] = reader.HandleForwardWordAsync,

      [(ConsoleKey.Home, ConsoleModifiers.None)] = reader.HandleBeginningOfLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.None)] = reader.HandleEndOfLineAsync,

      [(ConsoleKey.Home, ConsoleModifiers.Control)] = reader.HandleBeginningOfHistoryAsync,
      [(ConsoleKey.End, ConsoleModifiers.Control)] = reader.HandleEndOfHistoryAsync,

      [(ConsoleKey.UpArrow, ConsoleModifiers.None)] = reader.HandlePreviousHistoryAsync,
      [(ConsoleKey.DownArrow, ConsoleModifiers.None)] = reader.HandleNextHistoryAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = reader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = reader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = reader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = reader.HandleDeleteCharAsync,

      [(ConsoleKey.K, ConsoleModifiers.Control)] = reader.HandleKillLineAsync,
      [(ConsoleKey.Backspace, ConsoleModifiers.Control)] = reader.HandleBackwardKillWordAsync,
      [(ConsoleKey.U, ConsoleModifiers.Control)] = reader.HandleBackwardKillInputAsync,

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

      [(ConsoleKey.Z, ConsoleModifiers.Control)] = reader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleRedoAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Shift)] = reader.HandleSelectBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Shift)] = reader.HandleSelectForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = reader.HandleSelectNextWordAsync,

      [(ConsoleKey.Home, ConsoleModifiers.Shift)] = reader.HandleSelectBackwardsLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.Shift)] = reader.HandleSelectLineAsync,
      [(ConsoleKey.A, ConsoleModifiers.Control)] = reader.HandleSelectAllAsync,

      [(ConsoleKey.C, ConsoleModifiers.Control)] = reader.HandleCopyOrCancelLineAsync,
      [(ConsoleKey.X, ConsoleModifiers.Control)] = reader.HandleCutAsync,
      [(ConsoleKey.V, ConsoleModifiers.Control)] = reader.HandlePasteAsync,

      [(ConsoleKey.L, ConsoleModifiers.Control)] = reader.HandleClearScreenAsync,

      [(ConsoleKey.Insert, ConsoleModifiers.None)] = reader.HandleToggleInsertModeAsync,

      [(ConsoleKey.Escape, ConsoleModifiers.None)] = reader.HandleEscapeAsync,
    };
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None)
  ];
}
