#region Purpose
// Base class for parsing errors, carrying position and length.
#endregion

#region Design
// Parse errors are records with a position and length, and ToString is abstract so every error
// renders its own message. They are split from SemanticError on purpose: a parse error means the
// pattern could not be read, a semantic error means it was read but means something invalid. Concrete
// errors are registered in NuruJsonSerializerContext, so a new one needs a registration there to
// serialize under AOT.
#endregion

namespace TimeWarp.Nuru;

public abstract record ParseError(int Position, int Length)
{
  public abstract override string ToString();
}

public record InvalidParameterSyntaxError(
  int Position,
  int Length,
  string InvalidSyntax,
  string Suggestion
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid parameter syntax '{InvalidSyntax}' - use curly braces: {{{Suggestion}}}";
}

public record UnbalancedBracesError(
  int Position,
  int Length,
  string Pattern
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Unbalanced braces in route pattern: {Pattern}";
}

public record InvalidOptionFormatError(
  int Position,
  int Length,
  string InvalidOption
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid option format '{InvalidOption}' - options must start with '--' or '-'";
}

public record InvalidTypeConstraintError(
  int Position,
  int Length,
  string InvalidType
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid type constraint '{InvalidType}'. " +
    $"Built-in types: {BuiltInTypeNames.SupportedList}. " +
    "For custom types, ensure you register an IRouteTypeConverter and use a valid identifier name (e.g., 'fileinfo', 'MyType').";
}

public record InvalidCharacterError(
  int Position,
  int Length,
  string Character
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid character '{Character}'";
}

public record UnexpectedTokenError(
  int Position,
  int Length,
  string Found,
  string Expected
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: {Expected}, but found '{Found}'";
}

public record NullPatternError(
  int Position,
  int Length
) : ParseError(Position, Length)
{
  public override string ToString() =>
    "Route pattern cannot be null";
}

public record InvalidIdentifierError(
  int Position,
  int Length,
  string InvalidIdentifier
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid identifier '{InvalidIdentifier}' - identifiers must start with a letter or underscore and contain only letters, digits, and underscores";
}

public record InvalidModifierCombinationError(
  int Position,
  int Length,
  string ParameterName
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Invalid modifier combination in parameter '{ParameterName}' - cannot combine catch-all (*) and optional (?) modifiers";
}

public record AdjacentParametersError(
  int Position,
  int Length
) : ParseError(Position, Length)
{
  public override string ToString() =>
    $"Error at position {Position}: Adjacent parameters must be separated by whitespace " +
    "(e.g., '{a} {b}' rather than '{a}{b}')";
}
