#region Purpose
// Tokenizes route pattern strings into RouteTokens for the parser.
#endregion

#region Design
// Single-dash options tokenize as [SingleDash]+[Identifier] for BOTH single- and
// multi-character names (-h, -bl, -verbosity) — real-world tools (dotnet, msbuild)
// use multi-char shorts, and the parser/matcher accept them end-to-end.
// Standalone "--" followed by end/whitespace is EndOfOptions; otherwise DoubleDash.
// Whitespace separates tokens and is not itself a token.
// See documentation/developer/design/lexer/ for the full token-type rationale.
// Compound identifiers may contain single dashes such as no-edit. A trailing dash, as in test-, or a
// double dash inside an identifier, as in test--case, is scanned as an invalid token instead.
// Angle-bracket parameters such as <name> are scanned up to the closing bracket as one invalid token,
// so the parser can report that curly braces were meant. Other unrecognised characters also become
// invalid tokens. The lexer never throws; errors surface as tokens for the parser to report.
#endregion

namespace TimeWarp.Nuru;

internal class Lexer
{
#if !ANALYZER_BUILD
  private readonly ILogger<Lexer> Logger;
#endif
  private readonly string Input;
  private int Position;
  private readonly List<Token> Tokens = [];

#if !ANALYZER_BUILD
  public Lexer(string input) : this(input, null) { }

  public Lexer(string input, ILogger<Lexer>? logger = null)
  {
    this.Input = input ?? throw new ArgumentNullException(nameof(input));
    Logger = logger ?? NullLogger<Lexer>.Instance;
  }
#else
  public Lexer(string input)
  {
    this.Input = input ?? throw new ArgumentNullException(nameof(input));
  }
#endif

  public IReadOnlyList<Token> Tokenize()
  {
    Tokens.Clear();
    Position = 0;

#if !ANALYZER_BUILD
    ParsingLoggerMessages.StartingLexicalAnalysis(Logger, Input, null);
#endif

    while (!IsAtEnd())
    {
      ScanToken();
    }

    Tokens.Add(Token.EndOfInput(Position));

#if !ANALYZER_BUILD
    if (Logger.IsEnabled(LogLevel.Trace))
    {
      ParsingLoggerMessages.CompletedLexicalAnalysis(Logger, Tokens.Count, null);
      ParsingLoggerMessages.DumpingTokens(Logger, DumpTokens(Tokens), null);
    }
#endif

    return Tokens;
  }

  public static string DumpTokens(IReadOnlyList<Token> tokens)
  {
    ArgumentNullException.ThrowIfNull(tokens);

    StringBuilder stringBuilder = new();
    stringBuilder.Append("Tokens (").Append(tokens.Count).Append("): ");

    List<string> tokenStrings = [];
    foreach (Token token in tokens)
    {
      tokenStrings.Add(token.ToString());
    }

    stringBuilder.AppendJoin(" | ", tokenStrings);

    return stringBuilder.ToString();
  }

  private void ScanToken()
  {
    char c = Advance();

    switch (c)
    {
      case ' ':
      case '\t':
      case '\r':
      case '\n':
        break;

      case '{':
        AddToken(RouteTokenType.LeftBrace, "{");
        break;

      case '}':
        AddToken(RouteTokenType.RightBrace, "}");
        break;

      case ':':
        AddToken(RouteTokenType.Colon, ":");
        break;

      case '?':
        AddToken(RouteTokenType.Question, "?");
        break;

      case '|':
        AddToken(RouteTokenType.Pipe, "|");
        break;

      case '*':
        AddToken(RouteTokenType.Asterisk, "*");
        break;

      case '-':
        if (Match('-'))
        {
          if (IsAtEnd() || char.IsWhiteSpace(Peek()))
          {
            AddToken(RouteTokenType.EndOfOptions, "--");
          }
          else
          {
            AddToken(RouteTokenType.DoubleDash, "--");
          }
        }
        else
        {
          AddToken(RouteTokenType.SingleDash, "-");
        }

        break;

      case ',':
        AddToken(RouteTokenType.Comma, ",");
        break;

      case '<':
        ScanInvalidParameterSyntax();
        break;

      default:
        if (IsAlphaNumeric(c))
        {
          ScanIdentifier();
        }
        else
        {
          AddToken(RouteTokenType.Invalid, c.ToString());
        }

        break;
    }
  }

  private void ScanIdentifier()
  {
    int start = Position - 1;
    StringBuilder identifierStringBuilder = new();
    identifierStringBuilder.Append(Input[start]);

    while (!IsAtEnd())
    {
      char c = Peek();
      if (IsAlphaNumeric(c))
      {
        identifierStringBuilder.Append(Advance());
      }
      else if (c == '-')
      {
        if (Position + 1 >= Input.Length)
        {
          identifierStringBuilder.Append(Advance());
          AddToken(RouteTokenType.Invalid, identifierStringBuilder.ToString(), start);
          return;
        }

        char next = Input[Position + 1];
        if (next == '-')
        {
          while (!IsAtEnd() && (IsAlphaNumeric(Peek()) || Peek() == '-'))
          {
            identifierStringBuilder.Append(Advance());
          }

          AddToken(RouteTokenType.Invalid, identifierStringBuilder.ToString(), start);
          return;
        }
        else if (IsAlphaNumeric(next))
        {
          identifierStringBuilder.Append(Advance());
        }
        else
        {
          identifierStringBuilder.Append(Advance());
          AddToken(RouteTokenType.Invalid, identifierStringBuilder.ToString(), start);
          return;
        }
      }
      else
      {
        break;
      }
    }

    AddToken(RouteTokenType.Identifier, identifierStringBuilder.ToString(), start);
  }

  private void ScanInvalidParameterSyntax()
  {
    int start = Position - 1;
    StringBuilder invalidSyntaxStringBuilder = new();
    invalidSyntaxStringBuilder.Append('<');

    while (!IsAtEnd() && Peek() != '>')
    {
      invalidSyntaxStringBuilder.Append(Advance());
    }

    if (!IsAtEnd() && Peek() == '>')
    {
      invalidSyntaxStringBuilder.Append(Advance());
    }

    AddToken(RouteTokenType.Invalid, invalidSyntaxStringBuilder.ToString(), start);
  }

  private bool Match(char expected)
  {
    if (IsAtEnd() || Input[Position] != expected)
    {
      return false;
    }

    Position++;
    return true;
  }

  private char Advance()
  {
    return Input[Position++];
  }

  private char Peek()
  {
    return IsAtEnd() ? '\0' : Input[Position];
  }

  private bool IsAtEnd()
  {
    return Position >= Input.Length;
  }

  private static bool IsAlphaNumeric(char c)
  {
    return char.IsLetterOrDigit(c) || c == '_';
  }

  private void AddToken(RouteTokenType routeTokenType, string value)
  {
    int tokenStart = Position - value.Length;
    Tokens.Add(new Token(routeTokenType, value, tokenStart, value.Length));
  }

  private void AddToken(RouteTokenType routeTokenType, string value, int start)
  {
    Tokens.Add(new Token(routeTokenType, value, start, Position - start));
  }
}
