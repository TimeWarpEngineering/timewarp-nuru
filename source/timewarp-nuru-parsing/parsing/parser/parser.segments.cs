#region Purpose
// Segment-level parsing for route patterns: literals, parameters, options, end-of-options.
#endregion

#region Design
// Option forms: --long, --long,-s (comma alias), and single-dash shorts.
// Single-dash shorts may be MULTI-CHARACTER (-bl, -verbosity) to model real-world
// tools (dotnet, msbuild, java, find). Options are declared literally in route
// patterns and matched by exact token equality, so multi-char shorts are unambiguous.
// The trade-off: POSIX-style flag grouping (-la == -l -a) is deliberately NOT
// supported — grouping and multi-char shorts are mutually exclusive conventions,
// and grouping would require interpreting undeclared tokens.
// A second asterisk ({**name}) is a raw catch-all: the same catch-all, and the matcher
// copies every remaining token with no option check. One asterisk stays fail-closed.
// Parameter names use IsValidIdentifierFormat (letter or underscore, then letters, digits,
// and underscores). Hyphens stay legal on option names only (--dry-run).
// A parameter followed by a repeat marker, as in an option value with a trailing asterisk, means the
// option can be repeated. A catch-all inside an option is invalid parameter syntax. Combining
// catch-all with optional is rejected, and the error spans through the question mark so the
// squiggle underlines the offending modifier rather than just the name. Angle-bracket tokens get
// dedicated handling that reports the curly-brace form. After an unexpected token or a stray right
// brace the parser consumes it, otherwise it would loop forever. End-of-options becomes its own
// segment type, not a literal. Invalid type constraints are reported with the shared built-in list.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser
{
  private LiteralSyntax ParseLiteral()
  {
    Token token = Consume(RouteTokenType.Identifier, "Expected identifier");
    return new LiteralSyntax(token.Value)
    {
      Position = token.Position,
      Length = token.Length
    };
  }

  private EndOfOptionsSyntax ParseEndOfOptions()
  {
    Token token = Consume(RouteTokenType.EndOfOptions, "Expected '--'");

    return new EndOfOptionsSyntax()
    {
      Position = token.Position,
      Length = token.Length
    };
  }

  private ParameterSyntax ParseParameter()
  {
    Token leftBraceToken = Consume(RouteTokenType.LeftBrace, "Expected '{'");
    int startPos = leftBraceToken.Position;

    bool isCatchAll = false;
    bool isRaw = false;
    if (Match(RouteTokenType.Asterisk))
    {
      isCatchAll = true;
      if (Match(RouteTokenType.Asterisk))
        isRaw = true;
    }

    Token nameToken = Consume(RouteTokenType.Identifier, "Expected parameter name");
    string paramName = nameToken.Value;

    if (!IsValidIdentifierFormat(paramName))
    {
      AddParseError
      (
        new InvalidIdentifierError
        (
          nameToken.Position,
          nameToken.Length,
          paramName
        )
      );
    }

    bool isOptional = Match(RouteTokenType.Question);

    if (isCatchAll && isOptional)
    {
      AddParseError
      (
        new InvalidModifierCombinationError
        (
          startPos,
          Previous().EndPosition - startPos,
          paramName
        )
      );
    }

    string? typeConstraint = null;
    if (Match(RouteTokenType.Colon))
    {
      Token typeToken = Consume(RouteTokenType.Identifier, "Expected type name after ':'");
      typeConstraint = typeToken.Value;

      if (Match(RouteTokenType.Question))
      {
        isOptional = true;
        typeConstraint += "?";
      }

      string baseType = typeConstraint.TrimEnd('?');
      if (!IsValidIdentifierFormat(baseType))
      {
        AddParseError
        (
          new InvalidTypeConstraintError
          (
            typeToken.Position,
            typeToken.Length,
            baseType
          )
        );
      }
    }

    string? description = null;
    if (Match(RouteTokenType.Pipe))
    {
      description = ConsumeDescription(stopAtRightBrace: true);
    }

    if (!Check(RouteTokenType.RightBrace) && !HasClosingBraceBeforeNextParameter())
    {
      AddParseError(new UnbalancedBracesError(startPos, Previous().EndPosition - startPos, Pattern));
      throw new ParseException("Expected '}'");
    }

    Consume(RouteTokenType.RightBrace, "Expected '}'");
    return new ParameterSyntax(paramName, isCatchAll, isOptional, false, typeConstraint, description, isRaw)
    {
      Position = startPos,
      Length = Previous().EndPosition - startPos
    };
  }

  private bool HasClosingBraceBeforeNextParameter()
  {
    for (int i = CurrentIndex; i < Tokens.Count; i++)
    {
      switch (Tokens[i].RouteTokenType)
      {
        case RouteTokenType.RightBrace:
          return true;
        case RouteTokenType.LeftBrace:
        case RouteTokenType.EndOfInput:
          return false;
      }
    }

    return false;
  }

  private OptionSyntax ParseOption()
  {
    Token optionToken = Current();
    bool isLong = optionToken.RouteTokenType == RouteTokenType.DoubleDash;
    Advance();

    int startPos = optionToken.Position;
    Token optionNameToken = Consume(RouteTokenType.Identifier, "Expected option name");

    (string? longForm, string? shortForm) = ParseOptionForms(isLong, optionNameToken);

    bool isOptional = Match(RouteTokenType.Question);

    string? description = ParseOptionDescription();

    ParameterSyntax? parameterSyntax = ParseOptionParameter();

    int endPos = Previous().EndPosition;

    return new OptionSyntax(longForm, shortForm, description, parameterSyntax, isOptional)
    {
      Position = startPos,
      Length = endPos - startPos
    };
  }

  private (string? longForm, string? shortForm) ParseOptionForms(bool isLong, Token optionNameToken)
  {
    if (isLong)
    {
      string longForm = optionNameToken.Value;
      string? shortForm = null;

      if (Match(RouteTokenType.Comma))
      {
        Consume(RouteTokenType.SingleDash, "Expected '-' after comma");
        Token shortToken = Consume(RouteTokenType.Identifier, "Expected short option name");
        shortForm = shortToken.Value;
      }

      return (longForm, shortForm);
    }
    else
    {
      string shortForm = optionNameToken.Value;
      return (null, shortForm);
    }
  }

  private string? ParseOptionDescription()
  {
    if (Match(RouteTokenType.Pipe))
    {
      return ConsumeDescription(stopAtRightBrace: false);
    }

    return null;
  }

  private ParameterSyntax? ParseOptionParameter()
  {
    if (!Check(RouteTokenType.LeftBrace))
    {
      return null;
    }

    ParameterSyntax parameterSyntax = ParseParameter();

    if (parameterSyntax.IsCatchAll)
    {
      AddParseError
      (
        new InvalidParameterSyntaxError
        (
          parameterSyntax.Position,
          parameterSyntax.Length,
          $"{{*{parameterSyntax.Name}}}",
          parameterSyntax.Name
        )
      );
    }

    if (Match(RouteTokenType.Asterisk))
    {
      parameterSyntax = parameterSyntax with { IsRepeated = true };
    }

    return parameterSyntax;
  }

  private SegmentSyntax? ParseInvalidToken()
  {
    Token token = Advance();

    if (token.Value.StartsWith('<', StringComparison.Ordinal) && token.Value.EndsWith('>', StringComparison.Ordinal))
    {
      string paramName = token.Value[1..^1];

      AddParseError
      (
        new InvalidParameterSyntaxError
        (
          token.Position,
          token.Length,
          token.Value,
          paramName
        )
      );
    }
    else
    {
      AddParseError
      (
        new InvalidCharacterError
        (
          token.Position,
          token.Length,
          token.Value
        )
      );
    }

    return null;
  }

  private SegmentSyntax? HandleUnexpectedRightBrace()
  {
    Token token = Advance();
    AddParseError
    (
      new UnexpectedTokenError
      (
        token.Position,
        token.Length,
        "}",
        "Unexpected '}'"
      )
    );

    return null;
  }

  private SegmentSyntax? HandleUnexpectedToken()
  {
    Token token = Advance();
    AddParseError
    (
      new InvalidCharacterError
      (
        token.Position,
        token.Length,
        token.Value
      )
    );

    return null;
  }
}
