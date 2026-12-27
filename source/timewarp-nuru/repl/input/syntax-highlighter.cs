#region Purpose
// Colors REPL input as the user types, using the route patterns the generator supplied.
#endregion

#region Design
// Whitespace is not colored. An argument is colored as a command when it matches a known command,
// as a parameter when it contains special characters, otherwise with the default argument color.
#endregion

namespace TimeWarp.Nuru;

internal sealed class SyntaxHighlighter
{
  private readonly IShellCompletionProvider ShellCompletionProvider;
  private readonly ILogger<SyntaxHighlighter> Logger;

  public SyntaxHighlighter(IShellCompletionProvider shellCompletionProvider, ILoggerFactory? loggerFactory)
  {
    ShellCompletionProvider = shellCompletionProvider ?? EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider;
    Logger = loggerFactory?.CreateLogger<SyntaxHighlighter>() ?? NullLogger<SyntaxHighlighter>.Instance;
  }

  public string Highlight(string input)
  {
    if (string.IsNullOrEmpty(input))
      return input;

    ReplLoggerMessages.SyntaxHighlightingStarted(Logger, input, null);
    List<CommandLineToken> tokens = CommandLineParser.ParseWithPositions(input);
    ReplLoggerMessages.TokensGenerated(Logger, tokens.Count, null);

    StringBuilder highlightedStringBuilder = new();

    foreach (CommandLineToken commandLineToken in tokens)
    {
      ReplLoggerMessages.TokenProcessed(Logger, commandLineToken.ReplTokenType.ToString(), commandLineToken.Text, null);
      highlightedStringBuilder.Append(GetHighlightedToken(commandLineToken));
    }

    string result = highlightedStringBuilder.ToString();
    ReplLoggerMessages.HighlightedTextGenerated(Logger, result, null);
    return result;
  }

  private string GetHighlightedToken(CommandLineToken commandLineToken)
  {
    return commandLineToken.ReplTokenType switch
    {
      ReplTokenType.Command => commandLineToken.Text.WithStyle(SyntaxColors.CommandColor),
      ReplTokenType.StringLiteral => commandLineToken.Text.WithStyle(SyntaxColors.StringColor),
      ReplTokenType.Number => commandLineToken.Text.WithStyle(SyntaxColors.NumberColor),
      ReplTokenType.LongOption => commandLineToken.Text.WithStyle(SyntaxColors.KeywordColor),
      ReplTokenType.ShortOption => commandLineToken.Text.WithStyle(SyntaxColors.OperatorColor),
      ReplTokenType.Argument => DetermineArgumentHighlighting(commandLineToken),
      ReplTokenType.Whitespace => commandLineToken.Text,
      _ => commandLineToken.Text
    };
  }

  private string DetermineArgumentHighlighting(CommandLineToken commandLineToken)
  {
    if (ShellCompletionProvider.IsKnownCommand(commandLineToken.Text))
    {
      return commandLineToken.Text.WithStyle(SyntaxColors.CommandColor);
    }

    if
    (
      commandLineToken.Text.Contains('{', StringComparison.Ordinal) ||
      commandLineToken.Text.Contains('}', StringComparison.Ordinal) ||
      commandLineToken.Text.Contains(':', StringComparison.Ordinal)
    )
    {
      return commandLineToken.Text.WithStyle(SyntaxColors.ParameterColor);
    }

    return commandLineToken.Text.WithStyle(SyntaxColors.DefaultTokenColor);
  }
}
