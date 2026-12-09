#region Purpose
// ReplConsoleReader partial for YankLastArg and YankNthArg, which insert arguments from history.
#endregion

#region Design
// Arguments are parsed from history lines with shell-like quoting and backslash escapes (quotes
// stripped), so a yanked argument is the logical value, not its raw text.
// YankLastArg removes the previous insertion only after a replacement is found, so a fruitless
// cycle leaves buffer and screen untouched; YankNthArg does not cycle. DigitArgument persists
// across kill-tracking resets until a yank consumes it.
// YankLastArg (Alt+.) inserts the last argument of the previous history entry; consecutive presses
// cycle to progressively older entries, and any other command resets the cycle.
// YankNthArg (Alt+Ctrl+Y) inserts argument N of the most recent entry, N from the digit argument
// (Alt+0..9, further digits append to form multi-digit numbers); default is index 1, the first
// argument after the command name, and index 0 is the command name. N is clamped to range.
// Argument parsing: whitespace separates; single and double quotes preserve whitespace; backslash
// escapes the next character, including quotes inside quotes.
// If no older entry with arguments exists, the current yank stays and any pending digit is cleared.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private bool LastCommandWasYankArg;
  private int YankArgHistoryIndex;
  private int LastYankArgStart;
  private int LastYankArgLength;
  private int? DigitArgument;

  internal Task HandleYankLastArgAsync()
  {
    if (History.Count == 0)
      return Task.CompletedTask;

    int historyIndexToUse = LastCommandWasYankArg
      ? YankArgHistoryIndex - 1
      : History.Count - 1;

    while (historyIndexToUse >= 0)
    {
      string[] args = ParseHistoryArguments(History[historyIndexToUse]);
      if (args.Length > 0)
      {
        ClearSelection();
        SaveUndoState(isCharacterInput: false);

        if (LastCommandWasYankArg &&
            LastYankArgLength > 0 && LastYankArgStart >= 0 &&
            LastYankArgStart + LastYankArgLength <= UserInput.Length)
        {
          UserInput = UserInput[..LastYankArgStart] + UserInput[(LastYankArgStart + LastYankArgLength)..];
          CursorPosition = LastYankArgStart;
        }

        int argIndex = DigitArgument.HasValue
          ? Math.Min(DigitArgument.Value, args.Length - 1)
          : args.Length - 1;

        string argToInsert = args[argIndex];

        LastYankArgStart = CursorPosition;
        LastYankArgLength = argToInsert.Length;
        UserInput = UserInput[..CursorPosition] + argToInsert + UserInput[CursorPosition..];
        CursorPosition += argToInsert.Length;

        YankArgHistoryIndex = historyIndexToUse;
        LastCommandWasYankArg = true;
        DigitArgument = null;

        TabCompletionHandler.Reset();
        RedrawLine();
        return Task.CompletedTask;
      }

      historyIndexToUse--;
    }

    DigitArgument = null;
    return Task.CompletedTask;
  }

  internal Task HandleYankNthArgAsync()
  {
    if (History.Count == 0)
      return Task.CompletedTask;

    string lastCommand = History[^1];
    string[] args = ParseHistoryArguments(lastCommand);

    if (args.Length == 0)
      return Task.CompletedTask;

    ClearSelection();
    SaveUndoState(isCharacterInput: false);

    int argIndex = DigitArgument ?? 1;

    if (argIndex >= args.Length)
      argIndex = args.Length - 1;
    if (argIndex < 0)
      argIndex = 0;

    string argToInsert = args[argIndex];

    LastYankArgStart = CursorPosition;
    LastYankArgLength = argToInsert.Length;
    UserInput = UserInput[..CursorPosition] + argToInsert + UserInput[CursorPosition..];
    CursorPosition += argToInsert.Length;

    LastCommandWasYankArg = false;
    DigitArgument = null;

    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal void HandleDigitArgument(int digit)
  {
    if (DigitArgument.HasValue)
    {
      DigitArgument = (DigitArgument.Value * 10) + digit;
    }
    else
    {
      DigitArgument = digit;
    }
  }

  private void ResetYankArgTracking()
  {
    LastCommandWasYankArg = false;
  }

  internal static string[] ParseHistoryArguments(string commandLine)
  {
    if (string.IsNullOrWhiteSpace(commandLine))
      return [];

    List<string> args = [];
    int i = 0;
    int length = commandLine.Length;

    while (i < length)
    {
      while (i < length && char.IsWhiteSpace(commandLine[i]))
        i++;

      if (i >= length)
        break;

      System.Text.StringBuilder argStringBuilder = new();
      char quoteChar = '\0';
      bool inQuotes = false;

      while (i < length)
      {
        char c = commandLine[i];

        if (inQuotes)
        {
          if (c == '\\' && i + 1 < length)
          {
            char next = commandLine[i + 1];
            if (next == quoteChar || next == '\\')
            {
              argStringBuilder.Append(next);
              i += 2;
              continue;
            }
          }

          if (c == quoteChar)
          {
            inQuotes = false;
            i++;
            continue;
          }

          argStringBuilder.Append(c);
          i++;
        }
        else
        {
          if (c == '\\' && i + 1 < length)
          {
            argStringBuilder.Append(commandLine[i + 1]);
            i += 2;
            continue;
          }

          if (c == '"' || c == '\'')
          {
            quoteChar = c;
            inQuotes = true;
            i++;
            continue;
          }

          if (char.IsWhiteSpace(c))
          {
            break;
          }

          argStringBuilder.Append(c);
          i++;
        }
      }

      if (argStringBuilder.Length > 0)
      {
        args.Add(argStringBuilder.ToString());
      }
    }

    return [.. args];
  }
}
