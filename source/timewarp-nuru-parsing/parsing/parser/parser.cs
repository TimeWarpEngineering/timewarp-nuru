#region Purpose
// Recursive descent parser for route patterns.
#endregion

#region Design
// The parser is split across parser.segments.cs, parser.validation.cs and parser.navigation.cs.
// Errors do not stop parsing: a segment error is recorded, the parser resynchronises and carries on,
// so one bad segment does not hide later ones.
// Adjacent parameter blocks with no whitespace, such as a-b braces back to back, are rejected, and the
// error spans the whole second parameter so editor squiggles cover the segment. That diagnostic is
// recorded even when parsing later throws, and the check itself does not throw.
// Copy description text from the pattern after the pipe up to the closing brace for a parameter
// or the next segment for an option. Trim outer whitespace and preserve punctuation and spacing inside.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser : IParser
{
#if !ANALYZER_BUILD
  private readonly ILogger<Parser> Logger;
  private readonly ILoggerFactory? LoggerFactory;
#endif
  private IReadOnlyList<Token> Tokens = [];
  private string Pattern = string.Empty;
  private int CurrentIndex;
  private List<ParseError>? ParseErrors;

#if !ANALYZER_BUILD
  public Parser() : this(null, null) { }

  public Parser(ILogger<Parser>? logger = null, ILoggerFactory? loggerFactory = null)
  {
    Logger = logger ?? NullLogger<Parser>.Instance;
    LoggerFactory = loggerFactory;
  }
#else
  public Parser() { }
#endif

  public ParseResult<Syntax> Parse(string pattern) => Parse(pattern, validatePattern: true);

  internal ParseResult<Syntax> Parse(string pattern, bool validatePattern)
  {
    ArgumentNullException.ThrowIfNull(pattern);

    Pattern = pattern;
    CurrentIndex = 0;
    ParseErrors = null;

#if !ANALYZER_BUILD
    Lexer lexer = LoggerFactory is not null
      ? new Lexer(pattern, LoggerFactory.CreateLogger<Lexer>())
      : new Lexer(pattern);
#else
    Lexer lexer = new(pattern);
#endif
    Tokens = lexer.Tokenize();

#if !ANALYZER_BUILD
    ParsingLoggerMessages.ParsingPattern(Logger, pattern, null);
    if (Logger.IsEnabled(LogLevel.Trace))
    {
      ParsingLoggerMessages.DumpingTokens(Logger, Lexer.DumpTokens(Tokens), null);
    }
#endif

    List<SegmentSyntax> segments = ParsePattern();
    Syntax syntax = new(segments);

    IReadOnlyList<SemanticError>? semanticErrors = validatePattern ? new PatternErrors().Collect(syntax) : null;

    ParseResult<Syntax> parseResult = new()
    {
      Value = syntax,
      ParseErrors = ParseErrors,
      SemanticErrors = semanticErrors
    };

#if !ANALYZER_BUILD
    if (parseResult.Success && Logger.IsEnabled(LogLevel.Debug))
    {
      ParsingLoggerMessages.DumpingAst(Logger, DumpAst(syntax), null);
    }
#endif

    return parseResult;
  }

  public static string DumpAst(Syntax syntax)
  {
    ArgumentNullException.ThrowIfNull(syntax);

    StringBuilder stringBuilder = new();
    stringBuilder.Append("→ ").Append(syntax.Segments.Count).Append(" segments: ");

    List<string> segmentList = [];
    for (int i = 0; i < syntax.Segments.Count; i++)
    {
      segmentList.Add(syntax.Segments[i].ToString());
    }

    stringBuilder.AppendJoin(", ", segmentList);

    return stringBuilder.ToString();
  }

  private List<SegmentSyntax> ParsePattern()
  {
    List<SegmentSyntax> segments = [];

    while (!IsAtEnd())
    {
      try
      {
        SegmentSyntax? segmentSyntax = ParseSegment();
        if (segmentSyntax is not null)
        {
          segments.Add(segmentSyntax);
        }
      }
      catch (ParseException)
      {
        Synchronize();
      }
    }

    return segments;
  }

  private SegmentSyntax? ParseSegment()
  {
    Token token = Peek();

    bool isAdjacentParameter = token.RouteTokenType == RouteTokenType.LeftBrace
        && CurrentIndex > 0
        && Previous().RouteTokenType == RouteTokenType.RightBrace
        && Previous().EndPosition == token.Position;

    SegmentSyntax? segmentSyntax = null;
    try
    {
      segmentSyntax = token.RouteTokenType switch
      {
        RouteTokenType.LeftBrace => ParseParameter(),
        RouteTokenType.DoubleDash or RouteTokenType.SingleDash => ParseOption(),
        RouteTokenType.EndOfOptions => ParseEndOfOptions(),
        RouteTokenType.Identifier => ParseLiteral(),
        RouteTokenType.Invalid => ParseInvalidToken(),
        RouteTokenType.RightBrace => HandleUnexpectedRightBrace(),
        _ => HandleUnexpectedToken()
      };
    }
    finally
    {
      if (isAdjacentParameter)
      {
        int length = segmentSyntax is not null ? segmentSyntax.Length : token.Length;
        AddParseError(new AdjacentParametersError(token.Position, length));
      }
    }

    return segmentSyntax;
  }

  private string ConsumeDescription(bool stopAtRightBrace)
  {
    int start = Previous().EndPosition;

    while (!IsAtEnd())
    {
      Token token = Peek();

      if (stopAtRightBrace && token.RouteTokenType == RouteTokenType.RightBrace)
      {
        break;
      }

      if (!stopAtRightBrace)
      {
        if (token.RouteTokenType is RouteTokenType.DoubleDash or RouteTokenType.SingleDash or RouteTokenType.LeftBrace or RouteTokenType.EndOfOptions)
        {
          break;
        }
      }

      Advance();
    }

    return Pattern.Substring(start, Peek().Position - start).Trim();
  }

  private void AddParseError(ParseError parseError)
  {
    ParseErrors ??= [];
    ParseErrors.Add(parseError);
  }
}
