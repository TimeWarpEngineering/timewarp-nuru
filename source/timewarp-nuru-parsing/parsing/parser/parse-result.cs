#region Purpose
// Result of a parsing operation: the value or the parse errors.
#endregion

#region Design
// Success means no parse errors and no semantic errors; Value is only meaningful on success.
#endregion

namespace TimeWarp.Nuru;

internal class ParseResult<T>
{
  public T? Value { get; init; }
  public IReadOnlyList<ParseError>? ParseErrors { get; init; }
  public IReadOnlyList<SemanticError>? SemanticErrors { get; init; }
  public bool Success => ParseErrors is null && SemanticErrors is null;
}
