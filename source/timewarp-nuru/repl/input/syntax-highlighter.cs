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
  private readonly IReplRouteProvider RouteProvider;
  private readonly ILogger<SyntaxHighlighter> Logger;

  public SyntaxHighlighter(IReplRouteProvider routeProvider, ILoggerFactory? loggerFactory)
  {
    RouteProvider = routeProvider ?? EmptyReplRouteProvider.Instance;
    Logger = loggerFactory?.CreateLogger<SyntaxHighlighter>() ?? NullLogger<SyntaxHighlighter>.Instance;
  }

  public string Highlight(string input)
  {
    if (string.IsNullOrEmpty(input))
      return input;

    ReplLoggerMessages.SyntaxHighlightingStarted(Logger, input, null);
    List<CommandLineToken> tokens = CommandLineParser.ParseWithPositions(input);
    ReplLoggerMessages.TokensGenerated(Logger, tokens.Count, null);

    StringBuilder highlighted = new();

    foreach (CommandLineToken token in tokens)
    {
      ReplLoggerMessages.TokenProcessed(Logger, token.Type.ToString(), token.Text, null);
      highlighted.Append(GetHighlightedToken(token));
    }

    string result = highlighted.ToString();
    ReplLoggerMessages.HighlightedTextGenerated(Logger, result, null);
    return result;
  }

  private string GetHighlightedToken(CommandLineToken token)
  {
    return token.Type switch
    {
      ReplTokenType.Command => token.Text.WithStyle(SyntaxColors.CommandColor),
      ReplTokenType.StringLiteral => token.Text.WithStyle(SyntaxColors.StringColor),
      ReplTokenType.Number => token.Text.WithStyle(SyntaxColors.NumberColor),
      ReplTokenType.LongOption => token.Text.WithStyle(SyntaxColors.KeywordColor),
      ReplTokenType.ShortOption => token.Text.WithStyle(SyntaxColors.OperatorColor),
      ReplTokenType.Argument => DetermineArgumentHighlighting(token),
      ReplTokenType.Whitespace => token.Text,
      _ => token.Text
    };
  }

  private string DetermineArgumentHighlighting(CommandLineToken token)
  {
    if (RouteProvider.IsKnownCommand(token.Text))
    {
      return token.Text.WithStyle(SyntaxColors.CommandColor);
    }

    if
    (
      token.Text.Contains('{', StringComparison.Ordinal) ||
      token.Text.Contains('}', StringComparison.Ordinal) ||
      token.Text.Contains(':', StringComparison.Ordinal)
    )
    {
      return token.Text.WithStyle(SyntaxColors.ParameterColor);
    }

    return token.Text.WithStyle(SyntaxColors.DefaultTokenColor);
  }
}
