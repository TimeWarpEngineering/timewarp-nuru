#region Purpose
// Recursive descent parser for route patterns.
#endregion

#region Design
// The parser is split across parser.segments.cs, parser.validation.cs and parser.navigation.cs.
// Errors do not stop parsing: a segment error is recorded, the parser resynchronises and carries on,
// so one bad segment does not hide later ones. After parsing, the SemanticValidator runs on the tree.
// Adjacent parameter blocks with no whitespace, such as a-b braces back to back, are rejected, and the
// error spans the whole second parameter so editor squiggles cover the segment. That diagnostic is
// recorded even when parsing later throws, and the check itself does not throw.
// Option descriptions run until a token that starts a new segment; unexpected tokens inside a
// description are skipped.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser : IParser
{
#if !ANALYZER_BUILD
  private readonly ILogger<Parser> Logger;
  private readonly ILoggerFactory? LoggerFactory;
#endif
  private IReadOnlyList<Token> Tokens = [];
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

  public ParseResult<Syntax> Parse(string pattern)
  {
    ArgumentNullException.ThrowIfNull(pattern);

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

    IReadOnlyList<SemanticError>? semanticErrors = SemanticValidator.Validate(syntax);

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
    List<string> description = [];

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

      if (token.RouteTokenType == RouteTokenType.Identifier)
      {
        description.Add(token.Value);
        Advance();
      }
      else if (token.RouteTokenType == RouteTokenType.EndOfInput)
      {
        break;
      }
      else
      {
        Advance();
      }
    }

    return string.Join(" ", description);
  }

  private void AddParseError(ParseError parseError)
  {
    ParseErrors ??= [];
    ParseErrors.Add(parseError);
  }
}
