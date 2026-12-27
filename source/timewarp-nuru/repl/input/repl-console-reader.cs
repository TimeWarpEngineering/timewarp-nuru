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
// UserInput is the source of truth. Search, selection and editing share a wrapped display.
// Clear only previously drawn cells. Track the end after writing to account for scrolling.
// Between keys the terminal can move the input. Recover its origin from the live cursor
// and the visible row offset where we last placed it.
// Some terminals defer an exact wrap until the next printable character. Complete it once
// before tracking the end or starting a continuation. Queued characters share one redraw.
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
//   and redraws the line. DrawInput handles line breaks in recalled history too.
// - WriteToTerminal lets custom key-binding actions emit output (e.g. the bell for Ctrl+G).
// - Search state saves the original input and cursor so cancel restores them; Ctrl+R searches
//   backward, Ctrl+S forward.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private readonly IReadOnlyList<string> History;
  private readonly IShellCompletionProvider ShellCompletionProvider;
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

  private int LastCursorVisualIndex;
  private bool PendingRedraw;
  private int LastDrawnDisplayLength;
  private int HiddenRows;

  public ReplConsoleReader
  (
    IEnumerable<string> history,
    IShellCompletionProvider shellCompletionProvider,
    ReplOptions replOptions,
    ILoggerFactory? loggerFactory,
    ITerminal terminal,
    CompletionSourceRegistry? completionSourceRegistry = null
  )
  {
    ArgumentNullException.ThrowIfNull(history);
    ArgumentNullException.ThrowIfNull(terminal);

    History = history as IReadOnlyList<string> ?? history.ToList();
    ShellCompletionProvider = shellCompletionProvider ?? EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider;
    ReplOptions = replOptions ?? new ReplOptions();
    SyntaxHighlighter = new SyntaxHighlighter(ShellCompletionProvider, loggerFactory);
    LoggerFactory = loggerFactory;
    Logger = LoggerFactory?.CreateLogger<ReplConsoleReader>() ?? NullLogger<ReplConsoleReader>.Instance;
    Terminal = terminal;
    TabCompletionHandler = new TabCompletionHandler(ShellCompletionProvider, terminal, ReplOptions, loggerFactory, completionSourceRegistry ?? new CompletionSourceRegistry());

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

  internal IReadOnlyDictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> ActiveBindings => KeyBindings;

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
    InitializeSingleLineDisplay();
  }

  internal async Task HandleEnterAsync()
  {
    int width = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    if (VisualIndex(CursorPosition, width) / width < LastDrawnDisplayLength / width)
      PositionCursor(LastDrawnDisplayLength, width);

    await Terminal.WriteLineAsync().ConfigureAwait(false);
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
    PendingRedraw = true;
  }

  private void FlushCharacters()
  {
    if (!PendingRedraw) return;

    PendingRedraw = false;
    RedrawLine();
  }

  private void RedrawLine() => DrawInput(ReplOptions.Prompt, UserInput, CursorPosition, search: false);

  private void AdoptPhysicalCursorAsNewSingleLineAnchor()
  {
    LastCursorVisualIndex = 0;
    LastDrawnDisplayLength = 0;
    HiddenRows = 0;
  }

  private void InitializeSingleLineDisplay()
  {
    int width = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    TrackEnd(ReplOptions.Prompt.Length, width);
  }

  private void TrackEnd(int length, int width)
  {
    int left = Terminal.GetCursorPosition().Left;
    if (length > 0 && length % width == 0 && left == width - 1 && width > 1)
      Terminal.WriteLine();

    LastCursorVisualIndex = length;
    HiddenRows = Terminal.BufferHeight > 0 ? Math.Max(0, (length / width) - Terminal.BufferHeight + 1) : 0;
    LastDrawnDisplayLength = length;
  }

  private int GetInputStartRow(int width) =>
    WrappedLineLayout.StartRow(Terminal.GetCursorPosition().Top, LastCursorVisualIndex, width, HiddenRows);

  private void DrawInput(string prompt, string text, int cursor, bool search)
  {
    ReplLoggerMessages.LineRedrawn(Logger, text, null);
    int width = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    int startRow = GetInputStartRow(width);
    Terminal.SetCursorPosition(0, startRow);
    if (LastDrawnDisplayLength > 0)
    {
      Terminal.Write(new string(' ', Math.Max(0, LastDrawnDisplayLength - (HiddenRows * width))));
      Terminal.SetCursorPosition(0, startRow);
    }

    int offset = 0;
    int visual = 0;
    int cursorIndex = 0;
    while (true)
    {
      int end = text.AsSpan(offset).IndexOfAny('\r', '\n');
      end = end < 0 ? text.Length : offset + end;
      string prefix = offset == 0 ? prompt : ContinuationPrompt;
      Terminal.Write(search || !ReplOptions.EnableColors ? prefix : prefix.WithStyle(ReplOptions.PromptColor));
      visual += prefix.Length;
      if (cursor >= offset)
        cursorIndex = visual + Math.Min(cursor, end) - offset;

      WriteContent(text[offset..end], offset, search);
      visual += end - offset;
      if (end == text.Length) break;

      if (visual % width != 0 || Terminal.GetCursorPosition().Left != 0)
        Terminal.WriteLine();
      visual = WrappedLineLayout.NextLine(visual, width);
      offset = end + (text.AsSpan(end).StartsWith("\r\n", StringComparison.Ordinal) ? 2 : 1);
    }

    TrackEnd(visual, width);
    PositionCursor(cursorIndex, width);
  }

  private void WriteContent(string line, int offset, bool search)
  {
    if (search)
    {
      Terminal.Write(line);
      return;
    }

    if (CurrentSelection.IsActive && CurrentSelection.IsValidFor(UserInput.Length))
    {
      int start = Math.Clamp(CurrentSelection.Start - offset, 0, line.Length);
      int end = Math.Clamp(CurrentSelection.End - offset, 0, line.Length);
      if (start < end)
      {
        WriteHighlighted(line[..start]);
        Terminal.Write($"\u001b[7m{line[start..end]}\u001b[0m");
        WriteHighlighted(line[end..]);
        return;
      }
    }

    WriteHighlighted(line);
  }

  private void WriteHighlighted(string text) =>
    Terminal.Write(ReplOptions.EnableColors ? SyntaxHighlighter.Highlight(text) : text);

  private int VisualIndex(int position, int width)
  {
    int index = ReplOptions.Prompt.Length;
    for (int i = 0; i < position; i++)
    {
      if (UserInput[i] is '\r' or '\n')
      {
        if (UserInput[i] == '\r' && i + 1 < position && UserInput[i + 1] == '\n') i++;
        index = WrappedLineLayout.NextLine(index, width) + ContinuationPrompt.Length;
      }
      else
      {
        index++;
      }
    }

    return index;
  }

  private void UpdateCursorPosition()
  {
    int width = WrappedLineLayout.EffectiveWindowWidth(Terminal.WindowWidth);
    PositionCursor(VisualIndex(CursorPosition, width), width);
  }

  private void PositionCursor(int index, int width)
  {
    (int column, int rowOffset) = WrappedLineLayout.MapCursor(index, width);
    ReplLoggerMessages.CursorPositionUpdated(Logger, ReplOptions.Prompt.Length, CursorPosition, null);
    Terminal.SetCursorPosition(column, GetInputStartRow(width) + Math.Max(0, rowOffset - HiddenRows));
    LastCursorVisualIndex = index;
  }
}
