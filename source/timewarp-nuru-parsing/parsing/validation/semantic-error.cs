#region Purpose
// Base class for semantic validation errors: valid syntax with incorrect meaning.
#endregion

#region Design
// Semantic errors are found after a successful parse, so the pattern's structure is known and the
// error can name the offending parameter or option. They stay separate from ParseError so callers can
// tell "unreadable" from "readable but invalid". Concrete errors are registered in
// NuruJsonSerializerContext for AOT-safe serialization.
#endregion

namespace TimeWarp.Nuru;

public abstract record SemanticError(int Position, int Length)
{
  public abstract override string ToString();
}

public record DuplicateParameterNamesError(
  int Position,
  int Length,
  string ParameterName
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Duplicate parameter name '{ParameterName}' found in route pattern";
}

public record ConflictingOptionalParametersError(
  int Position,
  int Length,
  IReadOnlyList<string> ConflictingParameters
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Multiple consecutive optional parameters create ambiguity: {string.Join(", ", ConflictingParameters)}";
}

public record CatchAllNotAtEndError(
  int Position,
  int Length,
  string CatchAllParameter,
  string FollowingSegment
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Catch-all parameter '{CatchAllParameter}' must be the last segment in the route (found '{FollowingSegment}' after it)";
}

public record MixedCatchAllWithOptionalError(
  int Position,
  int Length,
  string CatchAllParam,
  IReadOnlyList<string> OptionalParams
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Cannot mix optional parameters [{string.Join(", ", OptionalParams)}] with catch-all parameter '{CatchAllParam}' in the same route";
}

public record DuplicateOptionAliasError(
  int Position,
  int Length,
  string Alias,
  IReadOnlyList<string> ConflictingOptions,
  bool IsLongForm
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    IsLongForm
      ? $"Semantic Error at position {Position}: Option has duplicate long form '{Alias}' (conflicts with: {string.Join(", ", ConflictingOptions)})"
      : $"Semantic Error at position {Position}: Option has duplicate short form '{Alias}' (conflicts with: {string.Join(", ", ConflictingOptions)})";
}

public record OptionalBeforeRequiredError(
  int Position,
  int Length,
  string OptionalParam,
  string RequiredParam
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Optional parameter '{OptionalParam}' appears before required parameter '{RequiredParam}'";
}

public record InvalidEndOfOptionsSeparatorError(
  int Position,
  int Length,
  string Reason
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Invalid use of end-of-options separator: {Reason}";
}

public record RawCatchAllNotAloneError(
  int Position,
  int Length,
  string CatchAllParam
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Raw catch-all '{CatchAllParam}' must be the route's only parameter, with no options and no type constraint";
}

public record OptionsAfterEndOfOptionsSeparatorError(
  int Position,
  int Length,
  string Option
) : SemanticError(Position, Length)
{
  public override string ToString() =>
    $"Semantic Error at position {Position}: Option '{Option}' appears after end-of-options separator '--'";
}

