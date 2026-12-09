#region Purpose
// Splits a REPL input line into argument arrays, honoring quotes and escapes.
#endregion

#region Design
// Parse treats a backslash as an escape only before a quote or another backslash; any other
// backslash is kept literally. An empty quoted string ("" or '') still yields an argument.
// Tokenize returns positioned tokens for highlighting; a bare token is classified only as Number
// or Argument. Telling commands apart is left to SyntaxHighlighter, which knows the routes.
#endregion

namespace TimeWarp.Nuru;

internal static class CommandLineParser
{
  public static string[] Parse(string input)
  {
    if (string.IsNullOrWhiteSpace(input))
    {
      return [];
    }

    List<string> arguments = [];
    StringBuilder currentArgument = new();
    bool inQuotes = false;
    char quoteChar = '\0';
    bool escape = false;
    bool hasArgument = false;

    for (int i = 0; i < input.Length; i++)
    {
      char c = input[i];

      if (escape)
      {
        currentArgument.Append(c);
        escape = false;
        hasArgument = true;
        continue;
      }

      if (c == '\\' && i + 1 < input.Length)
      {
        char next = input[i + 1];
        if (next == '"' || next == '\'' || next == '\\')
        {
          escape = true;
          continue;
        }
      }

      if (!inQuotes)
      {
        if (c == '"' || c == '\'')
        {
          inQuotes = true;
          quoteChar = c;
          hasArgument = true;
        }
        else if (char.IsWhiteSpace(c))
        {
          if (hasArgument || currentArgument.Length > 0)
          {
            arguments.Add(currentArgument.ToString());
            currentArgument.Clear();
            hasArgument = false;
          }
        }
        else
        {
          currentArgument.Append(c);
          hasArgument = true;
        }
      }
      else
      {
        if (c == quoteChar)
        {
          inQuotes = false;
          quoteChar = '\0';
        }
        else
        {
          currentArgument.Append(c);
        }
      }
    }

    if (hasArgument || currentArgument.Length > 0)
    {
      arguments.Add(currentArgument.ToString());
    }

    return [.. arguments];
  }

  public static List<CommandLineToken> ParseWithPositions(string input)
  {
    List<CommandLineToken> tokens = [];

    if (string.IsNullOrWhiteSpace(input))
      return tokens;

    int position = 0;

    while (position < input.Length)
    {
      int whitespaceStart = position;
      while (position < input.Length && char.IsWhiteSpace(input[position]))
        position++;

      if (position > whitespaceStart)
      {
        tokens.Add(new CommandLineToken(
          input[whitespaceStart..position],
          ReplTokenType.Whitespace,
          whitespaceStart,
          position));
      }

      if (position >= input.Length) break;

      int tokenStart = position;

      if (input[position] == '"' || input[position] == '\'')
      {
        char quoteChar = input[position];
        position++;

        while (position < input.Length && input[position] != quoteChar)
        {
          if (input[position] == '\\' && position + 1 < input.Length)
            position++;
          position++;
        }

        if (position < input.Length) position++;

        tokens.Add(new CommandLineToken(
          input[tokenStart..position],
          ReplTokenType.StringLiteral,
          tokenStart,
          position));
      }
      else if (input[position] == '-')
      {
        while (position < input.Length && !char.IsWhiteSpace(input[position]))
          position++;

        string tokenText = input[tokenStart..position];
        ReplTokenType type = tokenText.StartsWith("--", StringComparison.Ordinal) ? ReplTokenType.LongOption : ReplTokenType.ShortOption;

        tokens.Add(new CommandLineToken(tokenText, type, tokenStart, position));
      }
      else
      {
        while (position < input.Length && !char.IsWhiteSpace(input[position]))
          position++;

        string tokenText = input[tokenStart..position];
        ReplTokenType type = DetermineArgumentType(tokenText);

        tokens.Add(new CommandLineToken(tokenText, type, tokenStart, position));
      }
    }

    return tokens;
  }

  private static ReplTokenType DetermineArgumentType(string token)
  {
    if (int.TryParse(token, out _) || double.TryParse(token, out _))
      return ReplTokenType.Number;

    return ReplTokenType.Argument;
  }
}
