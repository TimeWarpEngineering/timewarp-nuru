#region Purpose
// Core of ReplConsoleReader: fields, constructor, and the main ReadLine loop; other handlers live in
// partials.
#endregion

#region Design
// Linux ISIG consumes Ctrl+Z before Undo can see it. Disable signal keys throughout line editing
// so Ctrl+C copies or cancels while editing and interrupts commands during execution.
// BS (0x08) is Ctrl+H. Preserve distinct Ctrl+Backspace events and profiles without Ctrl+H.
// The reader is public, but handlers are internal: key-binding profiles receive the reader in
// IKeyBindingProfile.GetBindings(this) and bind Func<Task> delegates to those handlers, so the
// binding table is data (profile or JSON config) rather than a switch in the read loop.
// UserInput is the single source of truth for the line; the multiline buffer and the single-line
// wrap layout are projections synced to it before each redraw.
// Cursor and edit math index UserInput by UTF-16 code unit (see word-operations partial).
// Keys with no binding that are not control characters insert as text; key lookup normalizes
// modifiers to Ctrl/Alt/Shift only. Search consumes search keys and passes other keys back
// to normal dispatch. The session owns history.
// - Partials: cursor-movement, history, editing, search (Ctrl+R/Ctrl+S), kill-ring, undo,
//   selection, clipboard, and word-operations each hold one handler group.
// - Profile resolution order: explicit profile instance, then explicit non-default name, then JSON
//   config, then Default. The resolved profile name is exposed after construction.
// - ReadLine: Enter, Ctrl+M and Ctrl+J accept the line; handlers that signal EOF (e.g.
//   DeleteCharOrExit on an empty line) set ShouldExitRepl, which is reset on each read.
// - Typing a character saves grouped undo state, replaces any selection, honors overwrite mode,
//   and redraws the line. Recalled history containing newlines switches to multiline rendering.
// - WriteToTerminal lets custom key-binding actions emit output (e.g. the bell for Ctrl+G).
// - Search state saves the original input and cursor so cancel restores them; Ctrl+R searches
//   backward, Ctrl+S forward.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private readonly IReadOnlyList<string> History;
  private readonly IReplRouteProvider ReplRouteProvider;
  private readonly ReplOptions ReplOptions;
  private readonly SyntaxHighlighter SyntaxHighlighter;
  private readonly ILogger<ReplConsoleReader> Logger;
  private readonly ILoggerFactory? LoggerFactory;
  private readonly ITerminal Terminal;
  private readonly TabCompletionHandler TabCompletionHandler;
  private readonly Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> KeyBindings;
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> ExitKeys;
  private string UserInput = string.Empty;
  private int CursorPosition;
  private int HistoryIndex = -1;
  private string? PrefixSearchString;

  private EditMode CurrentEditMode = EditMode.Normal;
  private string SearchPattern = string.Empty;
  private int SearchMatchIndex = -1;
  private string SavedInputBeforeSearch = string.Empty;
  private int SavedCursorBeforeSearch;
  private bool SearchDirectionIsReverse = true;

  private readonly KillRing KillRing = new();
  private CommandKind LastCommandKind;
  private int LastYankStart;
  private int LastYankLength;

  private readonly UndoStack UndoStack = new();

  private readonly Selection CurrentSelection = new();

  private bool ShouldExitRepl;

  private int InputStartRow;
  private int LastCursorVisualIndex;
  private int LastDrawnDisplayLength;

  public ReplConsoleReader
  (
    IEnumerable<string> history,
    IReplRouteProvider replRouteProvider,
    ReplOptions replOptions,
    ILoggerFactory? loggerFactory,
    ITerminal terminal
  )
  {
    ArgumentNullException.ThrowIfNull(history);
    ArgumentNullException.ThrowIfNull(terminal);

    History = history as IReadOnlyList<string> ?? history.ToList();
    ReplRouteProvider = replRouteProvider ?? EmptyReplRouteProvider.SharedEmptyReplRouteProvider;
    ReplOptions = replOptions ?? new ReplOptions();
    SyntaxHighlighter = new SyntaxHighlighter(ReplRouteProvider, loggerFactory);
    LoggerFactory = loggerFactory;
    Logger = LoggerFactory?.CreateLogger<ReplConsoleReader>() ?? NullLogger<ReplConsoleReader>.Instance;
    Terminal = terminal;
    TabCompletionHandler = new TabCompletionHandler(ReplRouteProvider, terminal, ReplOptions, loggerFactory);

    IKeyBindingProfile keyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile
    (
      ReplOptions.KeyBindingProfile,
      ReplOptions.KeyBindingProfileName,
      KeyBindingConfigLoader.CreateDefaultSearch(),
      Logger
    );
    ProfileName = keyBindingProfile.Name;
    RegisterCommandKinds();
    KeyBindings = keyBindingProfile.GetBindings(this);
    ExitKeys = keyBindingProfile.GetExitKeys();
  }

  internal string ProfileName { get; }

  public async Task<string?> ReadLineAsync(string prompt)
  {
    ArgumentException.ThrowIfNullOrEmpty(prompt);

    if (!OperatingSystem.IsLinux())
      return await ReadLineCoreAsync(prompt).ConfigureAwait(false);

    bool previous = Terminal.TreatControlCAsInput;
    try
    {
      Terminal.TreatControlCAsInput = true;
      return await ReadLineCoreAsync(prompt).ConfigureAwait(false);
    }
    finally
    {
      Terminal.TreatControlCAsInput = previous;
    }
  }

  private async Task<string?> ReadLineCoreAsync(string prompt)
  {
    ReplLoggerMessages.ReadLineStarted(Logger, prompt, History.Count, null);

    string formattedPrompt = PromptFormatter.Format(prompt, ReplOptions.EnableColors, ReplOptions.PromptColor);
    Terminal.Write(formattedPrompt);

    BeginLine();

    while (true)
    {
      ConsoleKeyInfo consoleKeyInfo = Terminal.ReadKey(true);

      ReplLoggerMessages.KeyPressed(Logger, consoleKeyInfo.Key.ToString(), CursorPosition, null);

      if (await DispatchKeyAsync(consoleKeyInfo).ConfigureAwait(false))
        return ShouldExitRepl ? null : UserInput;
    }
  }

  internal void BeginLine()
  {
    UserInput = string.Empty;
    CursorPosition = 0;
    HistoryIndex = History.Count;
    ShouldExitRepl = false;
    CurrentEditMode = EditMode.Normal;
    CurrentSelection.Clear();
    LastCommandKind = CommandKind.Other;
    PrepareCommand(CommandKind.Other);
    UndoStack.Clear();
    UndoStack.SetInitialState(string.Empty, 0);
    InputMultilineBuffer.Clear();
    InitializeSingleLineDisplay();
  }

  internal async Task HandleEnterAsync()
  {
    await Terminal.WriteLineAsync().ConfigureAwait(false);
    InputMultilineBuffer.Clear();
  }

  internal Task HandleTabAsync() => HandleTabCompletionAsync(reverse: false);

  internal Task HandleReverseTabAsync() => HandleTabCompletionAsync(reverse: true);

  private Task HandleTabCompletionAsync(bool reverse)
  {
    (UserInput, CursorPosition, bool displayedCandidates) = TabCompletionHandler.HandleTab(UserInput, CursorPosition, reverse);
    if (displayedCandidates)
      AdoptPhysicalCursorAsNewSingleLineAnchor();

    RedrawLine();
    return Task.CompletedTask;
  }

  public void Write(string text) => Terminal.Write(text);

  internal Task HandlePossibleCompletionsAsync()
  {
    if (TabCompletionHandler.ShowPossibleCompletions(UserInput, CursorPosition))
    {
      AdoptPhysicalCursorAsNewSingleLineAnchor();
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  private void HandleCharacter(char charToInsert)
  {
    ReplLoggerMessages.CharacterInserted(Logger, charToInsert, CursorPosition, null);

    SaveUndoState(isCharacterInput: true);

    if (CurrentSelection.IsActive)
    {
      (int start, int end) = CurrentSelection.GetClampedBounds(UserInput.Length);
      UserInput = UserInput[..start] + charToInsert + UserInput[end..];
      CursorPosition = start + 1;
      CurrentSelection.Clear();
    }
    else if (IsOverwriteMode && CursorPosition < UserInput.Length)
    {
      UserInput = UserInput[..CursorPosition] + charToInsert + UserInput[(CursorPosition + 1)..];
      CursorPosition++;
    }
    else
    {
      UserInput = UserInput[..CursorPosition] + charToInsert + UserInput[CursorPosition..];
      CursorPosition++;
    }

    ReplLoggerMessages.UserInputChanged(Logger, UserInput, CursorPosition, null);
    RedrawLine();
  }

  private void RedrawLine()
  {
    if (UserInput.Contains('\n', StringComparison.Ordinal) || UserInput.Contains('\r', StringComparison.Ordinal))
    {
      SyncToMultilineBuffer();
      RedrawMultiline();
      return;
    }

    if (IsMultilineMode)
    {
      SyncToMultilineBuffer();
      RedrawMultiline();
      return;
    }

    ReplLoggerMessages.LineRedrawn(Logger, UserInput, null);

    int displayLength = ReplOptions.Prompt.Length + UserInput.Length;
    ClearOccupiedDisplayRows(displayLength);
    WriteSingleLinePromptAndInput();
    LastDrawnDisplayLength = displayLength;
    UpdateCursorPosition();
  }

  private void AdoptPhysicalCursorAsNewSingleLineAnchor()
  {
    (int _, int top) = Terminal.GetCursorPosition();
    InputStartRow = top < 0 ? 0 : top;
    LastCursorVisualIndex = 0;
    LastDrawnDisplayLength = 0;
  }

  private void InitializeSingleLineDisplay()
  {
    int promptLength = ReplOptions.Prompt.Length;
    int windowWidth = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    (int _, int top) = Terminal.GetCursorPosition();
    InputStartRow = WrappedLineLayout.StartRow(top, promptLength, windowWidth);
    LastCursorVisualIndex = promptLength;
    LastDrawnDisplayLength = promptLength;
  }

  private void ClearOccupiedDisplayRows(int nextDisplayLength)
  {
    int windowWidth = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    (int _, int currentTop) = Terminal.GetCursorPosition();
    int startRow = WrappedLineLayout.StartRow(currentTop, LastCursorVisualIndex, windowWidth);
    int rowsToClear = WrappedLineLayout.RowsToClear(LastDrawnDisplayLength, nextDisplayLength, windowWidth);
    string blankRow = new(' ', windowWidth);

    for (int rowOffset = 0; rowOffset < rowsToClear; rowOffset++)
    {
      Terminal.SetCursorPosition(0, startRow + rowOffset);
      Terminal.Write(blankRow);
    }

    Terminal.SetCursorPosition(0, startRow);
    InputStartRow = startRow;
  }

  private void WriteSingleLinePromptAndInput()
  {
    Terminal.Write(PromptFormatter.Format(ReplOptions));

    if (ReplOptions.EnableColors)
    {
      Terminal.Write(SyntaxHighlighter.Highlight(UserInput));
    }
    else
    {
      Terminal.Write(UserInput);
    }
  }

  private void UpdateCursorPosition()
  {
    int promptLength = ReplOptions.Prompt.Length;
    int visualIndex = promptLength + CursorPosition;
    int windowWidth = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    (int column, int rowOffset) = WrappedLineLayout.MapCursor(visualIndex, windowWidth);

    ReplLoggerMessages.CursorPositionUpdated(Logger, promptLength, CursorPosition, null);

    Terminal.SetCursorPosition(column, InputStartRow + rowOffset);
    LastCursorVisualIndex = visualIndex;
  }
}
