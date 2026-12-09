#region Purpose
// ReplConsoleReader partial for interactive history search (Ctrl+R and Ctrl+S).
#endregion

#region Design
// Search is a separate EditMode: while active, HandleSearchModeKeyAsync consumes keys directly and
// the key-binding table is bypassed. Entering saves the input and cursor so Escape or Ctrl+G
// restores them; Enter accepts the match and submits. Any other key accepts the match, exits
// search, then dispatches through the normal bindings. Matching is case-insensitive substring.
// Refining the pattern re-tests the current match before moving, so the selection does not jump.
// The search prompt renders as (reverse-i-search)`pattern': matched_text. Backspace shortens the
// pattern and re-searches from the start; Ctrl+G cancels like Escape.
// Backward/forward search from the current match skips it unless the pattern is being refined.
#endregion

#region Open Questions
// When nothing matches, the prompt is only redrawn; showing a 'failing' indicator is not done.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleReverseSearchHistoryAsync()
  {
    if (CurrentEditMode == EditMode.Normal)
    {
      EnterSearchMode(reverse: true);
    }
    else if (CurrentEditMode == EditMode.Search)
    {
      SearchDirectionIsReverse = true;
      FindNextMatch(reverse: true);
    }

    return Task.CompletedTask;
  }

  internal Task HandleForwardSearchHistoryAsync()
  {
    if (CurrentEditMode == EditMode.Normal)
    {
      EnterSearchMode(reverse: false);
    }
    else if (CurrentEditMode == EditMode.Search)
    {
      SearchDirectionIsReverse = false;
      FindNextMatch(reverse: false);
    }

    return Task.CompletedTask;
  }

  private void EnterSearchMode(bool reverse)
  {
    SavedInputBeforeSearch = UserInput;
    SavedCursorBeforeSearch = CursorPosition;

    CurrentEditMode = EditMode.Search;
    SearchPattern = string.Empty;
    SearchMatchIndex = reverse ? History.Count : -1;
    SearchDirectionIsReverse = reverse;

    RedrawSearchLine();
  }

  private void ExitSearchMode(bool acceptMatch)
  {
    CurrentEditMode = EditMode.Normal;
    ClearSelection();

    if (acceptMatch && SearchMatchIndex >= 0 && SearchMatchIndex < History.Count)
    {
      UserInput = History[SearchMatchIndex];
      CursorPosition = UserInput.Length;
      HistoryIndex = SearchMatchIndex;
    }
    else
    {
      UserInput = SavedInputBeforeSearch;
      CursorPosition = SavedCursorBeforeSearch;
    }

    SearchPattern = string.Empty;
    SearchMatchIndex = -1;

    RedrawLine();
  }

  private async Task<string?> HandleSearchModeKeyAsync(ConsoleKeyInfo consoleKeyInfo)
  {
    ConsoleModifiers consoleModifiers = consoleKeyInfo.Modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt | ConsoleModifiers.Shift);

    if (consoleKeyInfo.Key == ConsoleKey.R && consoleModifiers == ConsoleModifiers.Control)
    {
      SearchDirectionIsReverse = true;
      FindNextMatch(reverse: true);
      return null;
    }

    if (consoleKeyInfo.Key == ConsoleKey.S && consoleModifiers == ConsoleModifiers.Control)
    {
      SearchDirectionIsReverse = false;
      FindNextMatch(reverse: false);
      return null;
    }

    if (consoleKeyInfo.Key == ConsoleKey.Enter)
    {
      ExitSearchMode(acceptMatch: true);
      await HandleEnterAsync().ConfigureAwait(false);
      return UserInput;
    }

    if (consoleKeyInfo.Key == ConsoleKey.Escape)
    {
      ExitSearchMode(acceptMatch: false);
      return null;
    }

    if (consoleKeyInfo.Key == ConsoleKey.Backspace)
    {
      if (SearchPattern.Length > 0)
      {
        SearchPattern = SearchPattern[..^1];
        SearchMatchIndex = SearchDirectionIsReverse ? History.Count : -1;
        FindNextMatch(SearchDirectionIsReverse);
      }

      return null;
    }

    if (consoleKeyInfo.Key == ConsoleKey.G && consoleModifiers == ConsoleModifiers.Control)
    {
      ExitSearchMode(acceptMatch: false);
      return null;
    }

    if (!char.IsControl(consoleKeyInfo.KeyChar))
    {
      SearchPattern += consoleKeyInfo.KeyChar;
      FindNextMatch(SearchDirectionIsReverse, includeCurrent: true);
      return null;
    }

    ExitSearchMode(acceptMatch: true);

    ConsoleModifiers normalizedConsoleModifiers = consoleKeyInfo.Modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt | ConsoleModifiers.Shift);
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKeyInfo.Key, normalizedConsoleModifiers);

    if (KeyBindings.TryGetValue(keyBinding, out Func<Task>? handler))
    {
      await handler().ConfigureAwait(false);
      if (ExitKeys.Contains(keyBinding))
      {
        return consoleKeyInfo.Key == ConsoleKey.Enter ? UserInput : null;
      }
    }

    return null;
  }

  private void FindNextMatch(bool reverse, bool includeCurrent = false)
  {
    if (History.Count == 0)
    {
      RedrawSearchLine();
      return;
    }

    int startIndex = SearchMatchIndex;

    if (reverse)
    {
      int searchIndex;
      if (startIndex >= History.Count)
        searchIndex = History.Count - 1;
      else
        searchIndex = includeCurrent ? startIndex : startIndex - 1;
      while (searchIndex >= 0)
      {
        if (string.IsNullOrEmpty(SearchPattern) ||
            History[searchIndex].Contains(SearchPattern, StringComparison.OrdinalIgnoreCase))
        {
          SearchMatchIndex = searchIndex;
          RedrawSearchLine();
          return;
        }

        searchIndex--;
      }
    }
    else
    {
      int searchIndex;
      if (startIndex < 0)
        searchIndex = 0;
      else
        searchIndex = includeCurrent ? startIndex : startIndex + 1;
      while (searchIndex < History.Count)
      {
        if (string.IsNullOrEmpty(SearchPattern) ||
            History[searchIndex].Contains(SearchPattern, StringComparison.OrdinalIgnoreCase))
        {
          SearchMatchIndex = searchIndex;
          RedrawSearchLine();
          return;
        }

        searchIndex++;
      }
    }

    RedrawSearchLine();
  }

  private void RedrawSearchLine()
  {
    (int _, int top) = Terminal.GetCursorPosition();
    Terminal.SetCursorPosition(0, top);

    Terminal.Write(new string(' ', Terminal.WindowWidth));

    Terminal.SetCursorPosition(0, top);

    string direction = SearchDirectionIsReverse ? "reverse" : "forward";
    string searchPrompt = $"({direction}-i-search)`{SearchPattern}': ";

    Terminal.Write(searchPrompt);

    if (SearchMatchIndex >= 0 && SearchMatchIndex < History.Count)
    {
      string matchedEntry = History[SearchMatchIndex];
      Terminal.Write(matchedEntry);
    }
  }
}
