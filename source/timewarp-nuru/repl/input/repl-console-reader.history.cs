#region Purpose
// ReplConsoleReader partial for history navigation handlers.
#endregion

#region Design
// Up/Down/Home/End navigate history; any normal history move clears PrefixSearchString.
// HistorySearchBackward/Forward match entries case-insensitively by prefix. The prefix is the current
// input when no prefix search is active, and is kept across repeated presses so results stay
// anchored to the original text. With no match the current state is left unchanged.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandlePreviousHistoryAsync()
  {
    if (HistoryIndex > 0)
    {
      HistoryIndex--;
      ClearSelection();
      UserInput = History[HistoryIndex];
      CursorPosition = UserInput.Length;
      PrefixSearchString = null;
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleNextHistoryAsync()
  {
    if (HistoryIndex < History.Count - 1)
    {
      HistoryIndex++;
      ClearSelection();
      UserInput = History[HistoryIndex];
      CursorPosition = UserInput.Length;
      PrefixSearchString = null;
      RedrawLine();
    }
    else if (HistoryIndex == History.Count - 1)
    {
      HistoryIndex = History.Count;
      ClearSelection();
      UserInput = string.Empty;
      CursorPosition = 0;
      PrefixSearchString = null;
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleBeginningOfHistoryAsync()
  {
    if (History.Count > 0)
    {
      HistoryIndex = 0;
      ClearSelection();
      UserInput = History[HistoryIndex];
      CursorPosition = UserInput.Length;
      PrefixSearchString = null;
      RedrawLine();
    }

    return Task.CompletedTask;
  }

  internal Task HandleEndOfHistoryAsync()
  {
    HistoryIndex = History.Count;
    ClearSelection();
    UserInput = string.Empty;
    CursorPosition = 0;
    PrefixSearchString = null;
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleHistorySearchBackwardAsync()
  {
    if (PrefixSearchString is null)
    {
      PrefixSearchString = UserInput;
    }

    int searchIndex = HistoryIndex - 1;
    while (searchIndex >= 0)
    {
      if (History[searchIndex].StartsWith(PrefixSearchString, StringComparison.OrdinalIgnoreCase))
      {
        HistoryIndex = searchIndex;
        ClearSelection();
        UserInput = History[HistoryIndex];
        CursorPosition = UserInput.Length;
        RedrawLine();
        return Task.CompletedTask;
      }

      searchIndex--;
    }

    return Task.CompletedTask;
  }

  internal Task HandleHistorySearchForwardAsync()
  {
    if (PrefixSearchString is null)
    {
      PrefixSearchString = UserInput;
    }

    int searchIndex = HistoryIndex + 1;
    while (searchIndex < History.Count)
    {
      if (History[searchIndex].StartsWith(PrefixSearchString, StringComparison.OrdinalIgnoreCase))
      {
        HistoryIndex = searchIndex;
        ClearSelection();
        UserInput = History[HistoryIndex];
        CursorPosition = UserInput.Length;
        RedrawLine();
        return Task.CompletedTask;
      }

      searchIndex++;
    }

    return Task.CompletedTask;
  }
}
