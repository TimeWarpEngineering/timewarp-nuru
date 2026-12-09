#region Purpose
// Token types produced by the route pattern lexer.
#endregion

#region Design
// Token Position and Length index into the original pattern text, and End is Position plus Length, so
// errors can underline the exact span. EndOfOptions is the standalone double dash and is distinct
// from DoubleDash, which starts a long option. Description text is everything after a pipe.
#endregion

namespace TimeWarp.Nuru;

internal enum RouteTokenType
{
  Literal,
  LeftBrace,
  RightBrace,
  Colon,
  Question,
  Pipe,
  Asterisk,
  DoubleDash,
  SingleDash,
  Comma,
  EndOfOptions,
  Identifier,
  Description,
  EndOfInput,
  Invalid
}

internal record Token(RouteTokenType RouteTokenType, string Value, int Position, int Length)
{
  public int EndPosition => Position + Length;

  public static Token EndOfInput(int position) => new(RouteTokenType.EndOfInput, string.Empty, position, 0);

  public static Token Invalid(string value, int position)
  {
    ArgumentNullException.ThrowIfNull(value, nameof(value));
    return new(RouteTokenType.Invalid, value, position, value.Length);
  }

  public override string ToString()
  {
    return $"[{RouteTokenType}] '{Value}' at position {Position}";
  }
}
