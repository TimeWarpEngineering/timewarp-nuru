#region Purpose
// Maps key binding action names, as written in keybindings.json, to ReplConsoleReader handlers.
#endregion

#region Design
// Config files can only name actions, so this registry is the bridge from the JSON string vocabulary
// to the reader's handler methods. Lookup is case-insensitive and static, so no reflection is needed
// and the vocabulary is trimming-safe. GetAvailableActions lists names for config authors and
// omits aliases such as TabComplete:reverse. Handlers are resolved through a factory per reader
// because they are instance methods; DigitArgument:N covers digits 0 to 9 with one registration loop.
// TabComplete:reverse is an alias of TabCompleteReverse. ToggleInsertMode switches the reader into
// overwrite mode; overwrite typing is not a separate action.
#endregion

namespace TimeWarp.Nuru;

public static class KeyBindingActionRegistry
{
  private static readonly (Dictionary<string, Func<ReplConsoleReader, Func<Task>>> Actions, string[] Names) Registry =
    CreateRegistry();

  private static (Dictionary<string, Func<ReplConsoleReader, Func<Task>>> Actions, string[] Names) CreateRegistry()
  {
    Dictionary<string, Func<ReplConsoleReader, Func<Task>>> actions = [with(StringComparer.OrdinalIgnoreCase)];
    List<string> names = [];

    Register(actions, names, "BackwardChar", static replConsoleReader => replConsoleReader.HandleBackwardCharAsync);
    Register(actions, names, "ForwardChar", static replConsoleReader => replConsoleReader.HandleForwardCharAsync);
    Register(actions, names, "BackwardWord", static replConsoleReader => replConsoleReader.HandleBackwardWordAsync);
    Register(actions, names, "ForwardWord", static replConsoleReader => replConsoleReader.HandleForwardWordAsync);
    Register(actions, names, "BeginningOfLine", static replConsoleReader => replConsoleReader.HandleBeginningOfLineAsync);
    Register(actions, names, "EndOfLine", static replConsoleReader => replConsoleReader.HandleEndOfLineAsync);

    Register(actions, names, "PreviousHistory", static replConsoleReader => replConsoleReader.HandlePreviousHistoryAsync);
    Register(actions, names, "NextHistory", static replConsoleReader => replConsoleReader.HandleNextHistoryAsync);
    Register(actions, names, "BeginningOfHistory", static replConsoleReader => replConsoleReader.HandleBeginningOfHistoryAsync);
    Register(actions, names, "EndOfHistory", static replConsoleReader => replConsoleReader.HandleEndOfHistoryAsync);
    Register(actions, names, "HistorySearchBackward", static replConsoleReader => replConsoleReader.HandleHistorySearchBackwardAsync);
    Register(actions, names, "HistorySearchForward", static replConsoleReader => replConsoleReader.HandleHistorySearchForwardAsync);
    Register(actions, names, "ReverseSearchHistory", static replConsoleReader => replConsoleReader.HandleReverseSearchHistoryAsync);
    Register(actions, names, "ForwardSearchHistory", static replConsoleReader => replConsoleReader.HandleForwardSearchHistoryAsync);

    Register(actions, names, "BackwardDeleteChar", static replConsoleReader => replConsoleReader.HandleBackwardDeleteCharAsync);
    Register(actions, names, "DeleteChar", static replConsoleReader => replConsoleReader.HandleDeleteCharAsync);
    Register(actions, names, "DeleteCharOrExit", static replConsoleReader => replConsoleReader.HandleDeleteCharOrExitAsync);
    Register(actions, names, "Escape", static replConsoleReader => replConsoleReader.HandleEscapeAsync);
    Register(actions, names, "KillLine", static replConsoleReader => replConsoleReader.HandleKillLineAsync);
    Register(actions, names, "DeleteWordBackward", static replConsoleReader => replConsoleReader.HandleDeleteWordBackwardAsync);
    Register(actions, names, "DeleteToLineStart", static replConsoleReader => replConsoleReader.HandleDeleteToLineStartAsync);
    Register(actions, names, "ClearScreen", static replConsoleReader => replConsoleReader.HandleClearScreenAsync);
    Register(actions, names, "ToggleInsertMode", static replConsoleReader => replConsoleReader.HandleToggleInsertModeAsync);

    Register(actions, names, "UpcaseWord", static replConsoleReader => replConsoleReader.HandleUpcaseWordAsync);
    Register(actions, names, "DowncaseWord", static replConsoleReader => replConsoleReader.HandleDowncaseWordAsync);
    Register(actions, names, "CapitalizeWord", static replConsoleReader => replConsoleReader.HandleCapitalizeWordAsync);
    Register(actions, names, "SwapCharacters", static replConsoleReader => replConsoleReader.HandleSwapCharactersAsync);
    Register(actions, names, "DeleteWord", static replConsoleReader => replConsoleReader.HandleDeleteWordAsync);
    Register(actions, names, "BackwardDeleteWord", static replConsoleReader => replConsoleReader.HandleBackwardDeleteWordAsync);

    Register(actions, names, "SelectBackwardChar", static replConsoleReader => replConsoleReader.HandleSelectBackwardCharAsync);
    Register(actions, names, "SelectForwardChar", static replConsoleReader => replConsoleReader.HandleSelectForwardCharAsync);
    Register(actions, names, "SelectBackwardWord", static replConsoleReader => replConsoleReader.HandleSelectBackwardWordAsync);
    Register(actions, names, "SelectNextWord", static replConsoleReader => replConsoleReader.HandleSelectNextWordAsync);
    Register(actions, names, "SelectBackwardsLine", static replConsoleReader => replConsoleReader.HandleSelectBackwardsLineAsync);
    Register(actions, names, "SelectLine", static replConsoleReader => replConsoleReader.HandleSelectLineAsync);
    Register(actions, names, "SelectAll", static replConsoleReader => replConsoleReader.HandleSelectAllAsync);
    Register(actions, names, "CopyOrCancelLine", static replConsoleReader => replConsoleReader.HandleCopyOrCancelLineAsync);
    Register(actions, names, "Cut", static replConsoleReader => replConsoleReader.HandleCutAsync);
    Register(actions, names, "Paste", static replConsoleReader => replConsoleReader.HandlePasteAsync);
    Register(actions, names, "DeleteSelection", static replConsoleReader => replConsoleReader.HandleDeleteSelectionAsync);

    Register(actions, names, "KillLineToRing", static replConsoleReader => replConsoleReader.HandleKillLineToRingAsync);
    Register(actions, names, "BackwardKillInput", static replConsoleReader => replConsoleReader.HandleBackwardKillInputAsync);
    Register(actions, names, "UnixWordRubout", static replConsoleReader => replConsoleReader.HandleUnixWordRuboutAsync);
    Register(actions, names, "KillWord", static replConsoleReader => replConsoleReader.HandleKillWordAsync);
    Register(actions, names, "BackwardKillWord", static replConsoleReader => replConsoleReader.HandleBackwardKillWordAsync);
    Register(actions, names, "Yank", static replConsoleReader => replConsoleReader.HandleYankAsync);
    Register(actions, names, "YankPop", static replConsoleReader => replConsoleReader.HandleYankPopAsync);

    Register(actions, names, "YankLastArg", static replConsoleReader => replConsoleReader.HandleYankLastArgAsync);
    Register(actions, names, "YankNthArg", static replConsoleReader => replConsoleReader.HandleYankNthArgAsync);
    for (int digit = 0; digit <= 9; digit++)
    {
      int captured = digit;
      Register
      (
        actions,
        names,
        $"DigitArgument:{captured}",
        replConsoleReader => () =>
        {
          replConsoleReader.HandleDigitArgument(captured);
          return Task.CompletedTask;
        }
      );
    }

    Register(actions, names, "Undo", static replConsoleReader => replConsoleReader.HandleUndoAsync);
    Register(actions, names, "Redo", static replConsoleReader => replConsoleReader.HandleRedoAsync);
    Register(actions, names, "RevertLine", static replConsoleReader => replConsoleReader.HandleRevertLineAsync);

    Register(actions, names, "TabComplete", static replConsoleReader => () => replConsoleReader.HandleTabCompletionAsync(reverse: false));
    Func<ReplConsoleReader, Func<Task>> tabReverse = static replConsoleReader => () => replConsoleReader.HandleTabCompletionAsync(reverse: true);
    Register(actions, names, "TabCompleteReverse", tabReverse);
    Register(actions, names, "TabComplete:reverse", tabReverse, alias: true);
    Register(actions, names, "PossibleCompletions", static replConsoleReader => replConsoleReader.HandlePossibleCompletionsAsync);

    Register(actions, names, "AddLine", static replConsoleReader => replConsoleReader.HandleAddLineAsync);
    Register(actions, names, "Enter", static replConsoleReader => replConsoleReader.HandleEnterAsync);

    return (actions, [.. names]);
  }

  public static Func<Task> GetAction(string name, ReplConsoleReader replConsoleReader)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    if (!Registry.Actions.TryGetValue(name.Trim(), out Func<ReplConsoleReader, Func<Task>>? factory))
    {
      throw new KeyBindingConfigException
      (
        $"Unknown key binding action '{name}'. Call GetAvailableActions for the supported names."
      );
    }

    return factory(replConsoleReader);
  }

  [SuppressMessage(
    "Design",
    "CA1024:Use properties where appropriate",
    Justification = "GetAvailableActions is the discoverability method for config authors.")]
  public static IReadOnlyList<string> GetAvailableActions() => Registry.Names;

  public static bool IsKnownAction(string name) =>
    !string.IsNullOrWhiteSpace(name) && Registry.Actions.ContainsKey(name.Trim());

  private static void Register
  (
    Dictionary<string, Func<ReplConsoleReader, Func<Task>>> actions,
    List<string> names,
    string name,
    Func<ReplConsoleReader, Func<Task>> factory,
    bool alias = false
  )
  {
    actions.Add(name, factory);
    if (!alias)
    {
      names.Add(name);
    }
  }
}
