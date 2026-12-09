#region Purpose
// Vi-inspired key binding profile that stays in insert mode, with Vi-style navigation keys.
#endregion

#region Design
// Insert-mode only: the profile has no modal state, so Escape clears the line instead of switching
// to a command mode. Ctrl+D is not an exit key; it deletes a character or signals EOF through the
// reader's exit flag, and Enter is the only accept-line chord.
// Not a full Vi modal editor: no normal/visual mode switching. ConsoleKey cannot distinguish
// Ctrl+[ from Escape, so only Escape is bound.
#endregion

#region Open Questions
// Full modal editing: Escape could switch to a normal mode with h/l (left/right), w/b (word),
// 0/$ (line start/end), k/j (history), and i (insert mode).
#endregion

namespace TimeWarp.Nuru;

public sealed class ViKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Vi";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader)
  {
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    return new Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>>
    {
      [(ConsoleKey.Enter, ConsoleModifiers.None)] = replConsoleReader.HandleEnterAsync,
      [(ConsoleKey.Enter, ConsoleModifiers.Shift)] = replConsoleReader.HandleAddLineAsync,

      [(ConsoleKey.Tab, ConsoleModifiers.None)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: false),
      [(ConsoleKey.Tab, ConsoleModifiers.Shift)] = () => replConsoleReader.HandleTabCompletionAsync(reverse: true),

      [(ConsoleKey.B, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardCharAsync,
      [(ConsoleKey.F, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardCharAsync,
      [(ConsoleKey.LeftArrow, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.None)] = replConsoleReader.HandleForwardCharAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardWordAsync,

      [(ConsoleKey.A, ConsoleModifiers.Control)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.E, ConsoleModifiers.Control)] = replConsoleReader.HandleEndOfLineAsync,
      [(ConsoleKey.Home, ConsoleModifiers.None)] = replConsoleReader.HandleBeginningOfLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.None)] = replConsoleReader.HandleEndOfLineAsync,

      [(ConsoleKey.P, ConsoleModifiers.Control)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.N, ConsoleModifiers.Control)] = replConsoleReader.HandleNextHistoryAsync,
      [(ConsoleKey.UpArrow, ConsoleModifiers.None)] = replConsoleReader.HandlePreviousHistoryAsync,
      [(ConsoleKey.DownArrow, ConsoleModifiers.None)] = replConsoleReader.HandleNextHistoryAsync,

      [(ConsoleKey.R, ConsoleModifiers.Control)] = replConsoleReader.HandleReverseSearchHistoryAsync,
      [(ConsoleKey.S, ConsoleModifiers.Control)] = replConsoleReader.HandleForwardSearchHistoryAsync,

      [(ConsoleKey.Backspace, ConsoleModifiers.None)] = replConsoleReader.HandleBackwardDeleteCharAsync,
      [(ConsoleKey.Delete, ConsoleModifiers.None)] = replConsoleReader.HandleDeleteCharAsync,
      [(ConsoleKey.D, ConsoleModifiers.Control)] = replConsoleReader.HandleDeleteCharOrExitAsync,

      [(ConsoleKey.W, ConsoleModifiers.Control)] = replConsoleReader.HandleUnixWordRuboutAsync,
      [(ConsoleKey.U, ConsoleModifiers.Control)] = replConsoleReader.HandleBackwardKillInputAsync,
      [(ConsoleKey.K, ConsoleModifiers.Control)] = replConsoleReader.HandleKillLineAsync,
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

      [(ConsoleKey.Z, ConsoleModifiers.Control)] = replConsoleReader.HandleUndoAsync,
      [(ConsoleKey.Z, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleRedoAsync,

      [(ConsoleKey.LeftArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardCharAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectForwardCharAsync,
      [(ConsoleKey.LeftArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardWordAsync,
      [(ConsoleKey.RightArrow, ConsoleModifiers.Control | ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectNextWordAsync,
      [(ConsoleKey.Home, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectBackwardsLineAsync,
      [(ConsoleKey.End, ConsoleModifiers.Shift)] = replConsoleReader.HandleSelectLineAsync,

      [(ConsoleKey.C, ConsoleModifiers.Control)] = replConsoleReader.HandleCopyOrCancelLineAsync,
      [(ConsoleKey.X, ConsoleModifiers.Control)] = replConsoleReader.HandleCutAsync,
      [(ConsoleKey.V, ConsoleModifiers.Control)] = replConsoleReader.HandlePasteAsync,

      [(ConsoleKey.L, ConsoleModifiers.Control)] = replConsoleReader.HandleClearScreenAsync,

      [(ConsoleKey.Escape, ConsoleModifiers.None)] = replConsoleReader.HandleEscapeAsync,
    };
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None),
  ];
}
