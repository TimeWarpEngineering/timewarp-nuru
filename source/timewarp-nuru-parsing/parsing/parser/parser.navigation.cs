#region Purpose
// Token navigation helpers for the parser (partial class).
#endregion

#region Design
// Error recovery skips tokens until one that plausibly starts a new segment.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser
{
  private bool Match(params RouteTokenType[] types)
  {
    foreach (RouteTokenType routeTokenType in types)
    {
      if (Check(routeTokenType))
      {
        Advance();
        return true;
      }
    }

    return false;
  }

  private bool Check(RouteTokenType routeTokenType)
  {
    return !IsAtEnd() && Peek().RouteTokenType == routeTokenType;
  }

  private Token Advance()
  {
    if (!IsAtEnd()) CurrentIndex++;
    return Previous();
  }

  private bool IsAtEnd()
  {
    return CurrentIndex >= Tokens.Count || Peek().RouteTokenType == RouteTokenType.EndOfInput;
  }

  private Token Peek()
  {
    return CurrentIndex < Tokens.Count ? Tokens[CurrentIndex] : Token.EndOfInput(0);
  }

  private Token Previous()
  {
    return Tokens[CurrentIndex - 1];
  }

  private Token Current()
  {
    return Tokens[CurrentIndex];
  }

  private Token Consume(RouteTokenType routeTokenType, string message)
  {
    if (Check(routeTokenType)) return Advance();
    Token token = Peek();
    AddParseError(new UnexpectedTokenError(token.Position, token.Length, token.Value, message));
    throw new ParseException(message);
  }

  private void Synchronize()
  {
    while (!IsAtEnd())
    {
      Token token = Peek();
      if (token.RouteTokenType is RouteTokenType.LeftBrace or RouteTokenType.DoubleDash or
          RouteTokenType.SingleDash or RouteTokenType.Identifier)
      {
        break;
      }

      Advance();
    }
  }
}
