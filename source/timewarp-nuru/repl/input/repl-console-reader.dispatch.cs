#region Purpose
// Own command adjacency and the lifetime of transient line-editor state.
#endregion

#region Design
// Cache each digit closure per reader so the catalog can identify it by delegate equality.
// Classify handlers rather than physical keys so profiles and JSON rebinding agree.
// PrepareCommand clears incompatible state before dispatch so handlers only perform the edit.
// Unrecognized actions interrupt every cycle. Only adjacent commands can reuse a saved span.
// A kill at the edge of the line must not append the next kill to an unrelated entry.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private enum CommandKind
  {
    Other, Character, Selection, UseSelection, Kill, Yank, YankArgument, NthArgument,
    Digit, Completion, PrefixSearch
  }

  private readonly Dictionary<Func<Task>, CommandKind> CommandKinds = [];

  internal (string Text, int Cursor) LineState => (UserInput, CursorPosition);

  private void RegisterCommandKinds()
  {
    Register(CommandKind.Kill, HandleKillLineAsync, HandleKillLineToRingAsync, HandleBackwardKillInputAsync,
      HandleUnixWordRuboutAsync, HandleKillWordAsync, HandleBackwardKillWordAsync,
      HandleDeleteWordAsync, HandleBackwardDeleteWordAsync, HandleDeleteWordBackwardAsync, HandleDeleteToLineStartAsync);
    Register(CommandKind.Yank, HandleYankAsync, HandleYankPopAsync);
    Register(CommandKind.YankArgument, HandleYankLastArgAsync);
    Register(CommandKind.NthArgument, HandleYankNthArgAsync);
    Register(CommandKind.Completion, HandleTabAsync, HandleReverseTabAsync);
    Register(CommandKind.PrefixSearch, HandleHistorySearchBackwardAsync, HandleHistorySearchForwardAsync);
    Register(CommandKind.Selection, HandleSelectBackwardCharAsync, HandleSelectForwardCharAsync,
      HandleSelectBackwardWordAsync, HandleSelectNextWordAsync, HandleSelectBackwardsLineAsync,
      HandleSelectLineAsync, HandleSelectAllAsync);
    Register(CommandKind.UseSelection, HandleBackwardDeleteCharAsync, HandleDeleteCharAsync,
      HandleDeleteCharOrExitAsync, HandleDeleteSelectionAsync, HandleCopyOrCancelLineAsync,
      HandleCutAsync, HandlePasteAsync);

    void Register(CommandKind commandKind, params Func<Task>[] handlers)
    {
      foreach (Func<Task> handler in handlers)
        CommandKinds.Add(handler, commandKind);
    }
  }

  private readonly Func<Task>?[] DigitHandlers = new Func<Task>?[10];

  internal Func<Task> BindDigit(int digit)
  {
    if (DigitHandlers[digit] is { } cached)
      return cached;

    Func<Task> handler = () =>
    {
      DigitArgument = (int)Math.Min(int.MaxValue, ((DigitArgument ?? 0) * 10L) + digit);
      return Task.CompletedTask;
    };
    CommandKinds.Add(handler, CommandKind.Digit);
    DigitHandlers[digit] = handler;
    return handler;
  }

  internal async Task<bool> DispatchKeyAsync(ConsoleKeyInfo consoleKeyInfo)
  {
    if (CurrentEditMode == EditMode.Search && ConsumeSearchKey(consoleKeyInfo))
      return false;

    (ConsoleKey Key, ConsoleModifiers Modifiers) binding = (consoleKeyInfo.Key, consoleKeyInfo.Modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt | ConsoleModifiers.Shift));

    if (OperatingSystem.IsLinux() && consoleKeyInfo.KeyChar == '\b'
        && binding == (ConsoleKey.Backspace, ConsoleModifiers.Control)
        && KeyBindings.ContainsKey((ConsoleKey.H, ConsoleModifiers.Control)))
    {
      binding = (ConsoleKey.H, ConsoleModifiers.Control);
    }

    KeyBindings.TryGetValue(binding, out Func<Task>? handler);
    if (handler is not null || char.IsControl(consoleKeyInfo.KeyChar))
      FlushCharacters();

    if (handler is null && char.IsControl(consoleKeyInfo.KeyChar))
      return false;

    CommandKind commandKind = handler is null ? CommandKind.Character : CommandKinds.GetValueOrDefault(handler);
    PrepareCommand(commandKind);
    int originalLength = UserInput.Length;
    if (handler is null)
    {
      HandleCharacter(consoleKeyInfo.KeyChar);
      if (!Terminal.KeyAvailable) FlushCharacters();
    }
    else
    {
      await handler().ConfigureAwait(false);
    }

    LastCommandKind = commandKind == CommandKind.Kill && UserInput.Length == originalLength ? CommandKind.Other : commandKind;
    return ShouldExitRepl || (handler is not null && ExitKeys.Contains(binding));
  }

  private void PrepareCommand(CommandKind commandKind)
  {
    if (commandKind != CommandKind.Character)
      UndoStack.EndCharacterGrouping();

    if (commandKind != CommandKind.Completion)
      TabCompletionHandler.Reset();

    if (commandKind != CommandKind.PrefixSearch)
      PrefixSearchString = null;

    if (LastCommandKind != CommandKind.Digit || commandKind is not (CommandKind.Digit or CommandKind.YankArgument or CommandKind.NthArgument))
      DigitArgument = null;

    if (commandKind != CommandKind.Yank || LastCommandKind != CommandKind.Yank)
    {
      KillRing.ResetYankPosition();
      LastYankStart = LastYankLength = 0;
    }

    if (commandKind != CommandKind.YankArgument || LastCommandKind != CommandKind.YankArgument)
    {
      YankArgHistoryIndex = -1;
      LastYankArgStart = LastYankArgLength = 0;
    }

    if (commandKind != CommandKind.Selection &&
        (!CurrentSelection.IsActive || commandKind is not (CommandKind.UseSelection or CommandKind.Character)))
    {
      bool redraw = CurrentSelection.IsActive;
      CurrentSelection.Clear();
      if (redraw)
        RedrawLine();
    }
  }
}
