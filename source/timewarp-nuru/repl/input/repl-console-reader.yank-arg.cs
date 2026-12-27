#region Purpose
// ReplConsoleReader partial for YankLastArg and YankNthArg, which insert arguments from history.
#endregion

#region Design
// Both commands re-encode the parsed value as one argument for the next parse.
// YankLastArg removes the previous insertion only after a replacement is found, so a fruitless
// cycle leaves buffer and screen untouched; YankNthArg does not cycle.
// YankLastArg (Alt+.) inserts the last argument of the previous history entry; consecutive presses
// cycle to progressively older entries, and any other command resets the cycle.
// YankNthArg (Alt+Ctrl+Y) inserts argument N of the most recent entry, N from the digit argument
// (Alt+0..9, further digits append to form multi-digit numbers); default is index 1, the first
// argument after the command name, and index 0 is the command name. N is clamped to range.
// If no older entry with arguments exists, the current yank stays and any pending digit is cleared.
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  private int YankArgHistoryIndex;
  private int LastYankArgStart;
  private int LastYankArgLength;
  private int? DigitArgument;

  internal Task HandleYankLastArgAsync()
  {
    if (History.Count == 0)
      return Task.CompletedTask;

    int historyIndexToUse = LastCommandKind == CommandKind.YankArgument
      ? YankArgHistoryIndex - 1
      : History.Count - 1;

    while (historyIndexToUse >= 0)
    {
      string[] args = CommandLineParser.Parse(History[historyIndexToUse]);
      if (args.Length > 0)
      {
        SaveUndoState(isCharacterInput: false);

        if (LastCommandKind == CommandKind.YankArgument &&
            LastYankArgLength > 0 && LastYankArgStart >= 0 &&
            LastYankArgStart + LastYankArgLength <= UserInput.Length)
        {
          UserInput = UserInput[..LastYankArgStart] + UserInput[(LastYankArgStart + LastYankArgLength)..];
          CursorPosition = LastYankArgStart;
        }

        int argIndex = DigitArgument.HasValue
          ? Math.Min(DigitArgument.Value, args.Length - 1)
          : args.Length - 1;

        string argToInsert = QuoteArgument(args[argIndex]);

        LastYankArgStart = CursorPosition;
        LastYankArgLength = argToInsert.Length;
        UserInput = UserInput[..CursorPosition] + argToInsert + UserInput[CursorPosition..];
        CursorPosition += argToInsert.Length;

        YankArgHistoryIndex = historyIndexToUse;

        RedrawLine();
        return Task.CompletedTask;
      }

      historyIndexToUse--;
    }

    return Task.CompletedTask;
  }

  internal Task HandleYankNthArgAsync()
  {
    if (History.Count == 0)
      return Task.CompletedTask;

    string lastCommand = History[^1];
    string[] args = CommandLineParser.Parse(lastCommand);

    if (args.Length == 0)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    int argIndex = DigitArgument ?? 1;

    if (argIndex >= args.Length)
      argIndex = args.Length - 1;
    if (argIndex < 0)
      argIndex = 0;

    string argToInsert = QuoteArgument(args[argIndex]);

    UserInput = UserInput[..CursorPosition] + argToInsert + UserInput[CursorPosition..];
    CursorPosition += argToInsert.Length;

    RedrawLine();
    return Task.CompletedTask;
  }

  private static string QuoteArgument(string value)
  {
    if (value.Length > 0 && !value.Any(char.IsWhiteSpace) && !value.Contains('"', StringComparison.Ordinal) &&
        !value.Contains('\'', StringComparison.Ordinal) && !value.Contains("\\\\", StringComparison.Ordinal))
    {
      return value;
    }

    string escaped = value.Replace("\\", "\\\\", StringComparison.Ordinal)
      .Replace("\"", "\\\"", StringComparison.Ordinal);
    return $"\"{escaped}\"";
  }
}
