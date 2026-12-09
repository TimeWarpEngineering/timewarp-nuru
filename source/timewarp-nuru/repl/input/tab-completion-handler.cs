#region Purpose
// Tab-completion logic for REPL input, including cycling and candidate display.
#endregion

#region Design
// Completion context is the parsed current line; if input ends in whitespace the NEXT word is
// completed. Candidates come from the route provider. A new candidate set saves the original input
// and shows all candidates; repeated Tab with the same set cycles through them, restoring the
// original input before computing new completions. State resets only when not cycling.
// The word to replace starts after the previous space before the cursor (a simple scan, not
// quote-aware). Candidates are displayed in columns.
#endregion

#region Open Questions
// Word-start detection only looks for a space; quoted arguments containing spaces are not handled.
#endregion

namespace TimeWarp.Nuru;

internal sealed class TabCompletionHandler
{
  private readonly IReplRouteProvider RouteProvider;
  private readonly ITerminal Terminal;
  private readonly ReplOptions ReplOptions;
  private readonly ILogger<TabCompletionHandler> Logger;
  private readonly CompletionState State = new();

  public TabCompletionHandler
  (
    IReplRouteProvider routeProvider,
    ITerminal terminal,
    ReplOptions replOptions,
    ILoggerFactory? loggerFactory
  )
  {
    ArgumentNullException.ThrowIfNull(terminal);

    RouteProvider = routeProvider ?? EmptyReplRouteProvider.Instance;
    Terminal = terminal;
    ReplOptions = replOptions ?? new ReplOptions();
    Logger = loggerFactory?.CreateLogger<TabCompletionHandler>() ?? NullLogger<TabCompletionHandler>.Instance;
  }

  public (string NewInput, int NewCursor, bool DisplayedCandidates) HandleTab(
    string currentInput,
    int currentCursor,
    bool reverse)
  {
    if (State.IsActive)
    {
      currentInput = State.OriginalInput!;
      currentCursor = State.OriginalCursor;
    }

    List<CompletionCandidate> candidates = GetCandidates(currentInput, currentCursor);

    if (candidates.Count == 0)
      return (currentInput, currentCursor, false);

    if (candidates.Count == 1)
    {
      (string newInput, int newCursor) = ApplySingleCompletion(currentInput, currentCursor, candidates[0]);
      return (newInput, newCursor, false);
    }

    return HandleMultipleCompletions(currentInput, currentCursor, candidates, reverse);
  }

  public bool ShowPossibleCompletions(string currentInput, int currentCursor)
  {
    List<CompletionCandidate> candidates = GetCandidates(currentInput, currentCursor);
    if (candidates.Count > 0)
    {
      DisplayCandidates(candidates, currentInput);
      return true;
    }

    return false;
  }

  public void Reset() => State.Reset();

  private List<CompletionCandidate> GetCandidates(string input, int cursor)
  {
    string inputUpToCursor = input[..cursor];
    string[] args = CommandLineParser.Parse(inputUpToCursor);

    bool hasTrailingSpace = inputUpToCursor.Length > 0 && char.IsWhiteSpace(inputUpToCursor[^1]);

    ReplLoggerMessages.TabCompletionTriggered(Logger, input, cursor, args, null);

    List<CompletionCandidate> candidates = [.. RouteProvider.GetCompletions(args, hasTrailingSpace)];

    ReplLoggerMessages.CompletionCandidatesGenerated(Logger, candidates.Count, null);

    return candidates;
  }

  private (string, int) ApplySingleCompletion(
    string input,
    int cursor,
    CompletionCandidate candidate,
    bool resetState = true)
  {
    if (resetState)
      State.Reset();

    int wordStart = FindWordStart(input, cursor);

    ReplLoggerMessages.CompletionApplied(Logger, candidate.Value, wordStart, null);

    string newInput = input[..wordStart] + candidate.Value + input[cursor..];
    int newCursor = wordStart + candidate.Value.Length;

    ReplLoggerMessages.UserInputChanged(Logger, newInput, newCursor, null);

    return (newInput, newCursor);
  }

  private (string, int, bool) HandleMultipleCompletions(
    string input,
    int cursor,
    List<CompletionCandidate> candidates,
    bool reverse)
  {
    List<string> candidateValues = candidates.ConvertAll(c => c.Value);

    if (!State.HasCandidates ||
        !candidateValues.SequenceEqual(State.Candidates))
    {
      State.BeginCycle(input, cursor);
      State.Candidates.Clear();
      State.Candidates.AddRange(candidateValues);
      State.Index = -1;
      DisplayCandidates(candidates, input);
      return (input, cursor, true);
    }

    State.Index = reverse
      ? (State.Index - 1 + candidates.Count) % candidates.Count
      : (State.Index + 1) % candidates.Count;

    ReplLoggerMessages.CompletionCycling(Logger, State.Index, candidates.Count, null);

    (string newInput, int newCursor) = ApplySingleCompletion(input, cursor, candidates[State.Index], resetState: false);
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

    int maxLen = candidates.Max(c => c.Value.Length) + 2;
    int columns = Math.Max(1, Terminal.WindowWidth / maxLen);

    for (int i = 0; i < candidates.Count; i++)
    {
      CompletionCandidate candidate = candidates[i];
      string padded = candidate.Value.PadRight(maxLen);

      ReplLoggerMessages.CompletionCandidateDetails(Logger, candidate.Value, null);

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
