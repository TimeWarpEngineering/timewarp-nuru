#region Purpose
// Tab-completion logic for REPL input, including cycling and candidate display.
#endregion

#region Design
// The shell protocol puts the executable at index zero. When input ends in whitespace the next word is
// completed. Both interfaces use DynamicCompletionHandler. A new candidate set saves the original input
// and shows all candidates; repeated Tab with the same set cycles through them, restoring the
// original input before computing new completions. State resets only when not cycling.
// The word to replace starts after the previous space before the cursor (a simple scan, not
// quote-aware). Candidates are displayed in columns.
// Recoverable failures during source lookup or enumeration leave the input editable.
#endregion

#region Open Questions
// Word-start detection only looks for a space; quoted arguments containing spaces are not handled.
#endregion

namespace TimeWarp.Nuru;

internal sealed class TabCompletionHandler
{
  private readonly IShellCompletionProvider ShellCompletionProvider;
  private readonly CompletionSourceRegistry CompletionSourceRegistry;
  private readonly string AppName = AppNameDetector.GetEffectiveAppName();
  private readonly ITerminal Terminal;
  private readonly ReplOptions ReplOptions;
  private readonly ILogger<TabCompletionHandler> Logger;
  private readonly CompletionState CompletionState = new();

  public TabCompletionHandler
  (
    IShellCompletionProvider shellCompletionProvider,
    ITerminal terminal,
    ReplOptions replOptions,
    ILoggerFactory? loggerFactory,
    CompletionSourceRegistry completionSourceRegistry
  )
  {
    ArgumentNullException.ThrowIfNull(terminal);

    ShellCompletionProvider = shellCompletionProvider ?? EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider;
    CompletionSourceRegistry = completionSourceRegistry;
    Terminal = terminal;
    ReplOptions = replOptions ?? new ReplOptions();
    Logger = loggerFactory?.CreateLogger<TabCompletionHandler>() ?? NullLogger<TabCompletionHandler>.Instance;
  }

  public (string NewInput, int NewCursor, bool WroteOutput) HandleTab(
    string currentInput,
    int currentCursor,
    bool reverse)
  {
    if (CompletionState.IsActive)
    {
      currentInput = CompletionState.OriginalInput!;
      currentCursor = CompletionState.OriginalCursor;
    }

    (List<CompletionCandidate> candidates, bool displayedError) = GetCandidates(currentInput, currentCursor);

    if (candidates.Count == 0)
      return (currentInput, currentCursor, displayedError);

    if (candidates.Count == 1)
    {
      (string newInput, int newCursor) = ApplySingleCompletion(currentInput, currentCursor, candidates[0]);
      return (newInput, newCursor, false);
    }

    return HandleMultipleCompletions(currentInput, currentCursor, candidates, reverse);
  }

  public bool ShowPossibleCompletions(string currentInput, int currentCursor)
  {
    (List<CompletionCandidate> candidates, bool displayedError) = GetCandidates(currentInput, currentCursor);
    if (candidates.Count > 0)
    {
      DisplayCandidates(candidates, currentInput);
      return true;
    }

    return displayedError;
  }

  public void Reset() => CompletionState.Reset();

  private (List<CompletionCandidate> Candidates, bool DisplayedError) GetCandidates(string input, int cursor)
  {
    string inputUpToCursor = input[..cursor];
    string[] args = CommandLineParser.Parse(inputUpToCursor);

    bool hasTrailingSpace = inputUpToCursor.Length > 0 && char.IsWhiteSpace(inputUpToCursor[^1]);

    ReplLoggerMessages.TabCompletionTriggered(Logger, input, cursor, args, null);

    int cursorIndex = hasTrailingSpace || args.Length == 0 ? args.Length + 1 : args.Length;
    CompletionContext completionContext = new([AppName, .. args], cursorIndex, hasTrailingSpace);
    string prefix = hasTrailingSpace || args.Length == 0 ? string.Empty : args[^1];
    List<CompletionCandidate> candidates;
    try
    {
      candidates = [.. DynamicCompletionHandler
        .GetCompletions(completionContext, CompletionSourceRegistry, ShellCompletionProvider)
        .Where(completionCandidate => !string.IsNullOrEmpty(completionCandidate.Value) &&
          completionCandidate.Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))];
    }
    catch (Exception exception) when (exception is not (OutOfMemoryException or StackOverflowException or AccessViolationException))
    {
      Terminal.WriteLine();
      Terminal.WriteErrorLine($"Completion failed: {exception.Message}");
      return ([], true);
    }

    ReplLoggerMessages.CompletionCandidatesGenerated(Logger, candidates.Count, null);

    return (candidates, false);
  }

  private (string, int) ApplySingleCompletion(
    string input,
    int cursor,
    CompletionCandidate completionCandidate,
    bool resetState = true)
  {
    if (resetState)
      CompletionState.Reset();

    int wordStart = FindWordStart(input, cursor);

    ReplLoggerMessages.CompletionApplied(Logger, completionCandidate.Value, wordStart, null);

    string newInput = input[..wordStart] + completionCandidate.Value + input[cursor..];
    int newCursor = wordStart + completionCandidate.Value.Length;

    ReplLoggerMessages.UserInputChanged(Logger, newInput, newCursor, null);

    return (newInput, newCursor);
  }

  private (string, int, bool) HandleMultipleCompletions(
    string input,
    int cursor,
    List<CompletionCandidate> candidates,
    bool reverse)
  {
    List<string> candidateValues = candidates.ConvertAll(completionCandidate => completionCandidate.Value);

    if (!CompletionState.HasCandidates ||
        !candidateValues.SequenceEqual(CompletionState.Candidates))
    {
      CompletionState.BeginCycle(input, cursor);
      CompletionState.Candidates.Clear();
      CompletionState.Candidates.AddRange(candidateValues);
      CompletionState.Index = -1;
      DisplayCandidates(candidates, input);
      return (input, cursor, true);
    }

    CompletionState.Index = reverse
      ? (CompletionState.Index - 1 + candidates.Count) % candidates.Count
      : (CompletionState.Index + 1) % candidates.Count;

    ReplLoggerMessages.CompletionCycling(Logger, CompletionState.Index, candidates.Count, null);

    (string newInput, int newCursor) = ApplySingleCompletion(input, cursor, candidates[CompletionState.Index], resetState: false);
    return (newInput, newCursor, false);
  }

  private void DisplayCandidates(
    List<CompletionCandidate> candidates,
    string currentInput)
  {
    ReplLoggerMessages.ShowCompletionCandidatesStarted(Logger, currentInput, null);

    Terminal.WriteLine();
    string header = "Available completions:";
    Terminal.WriteLine(ReplOptions.EnableColors ? header.Gray() : header);

    int maxLen = candidates.Max(completionCandidate => completionCandidate.Value.Length) + 2;
    int columns = Math.Max(1, Terminal.WindowWidth / maxLen);

    for (int i = 0; i < candidates.Count; i++)
    {
      CompletionCandidate completionCandidate = candidates[i];
      string padded = completionCandidate.Value.PadRight(maxLen);

      ReplLoggerMessages.CompletionCandidateDetails(Logger, completionCandidate.Value, null);

      Terminal.Write(padded);

      if ((i + 1) % columns == 0)
        Terminal.WriteLine();
    }

    if (candidates.Count % columns != 0)
      Terminal.WriteLine();
  }

  private static int FindWordStart(string line, int position)
  {
    for (int i = position - 1; i >= 0; i--)
    {
      if (char.IsWhiteSpace(line[i]))
        return i + 1;
    }

    return 0;
  }
}
