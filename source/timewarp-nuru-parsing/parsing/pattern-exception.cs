#region Purpose
// Exception thrown when a route pattern cannot be parsed or validated.
#endregion

#region Design
// Carries the structured ParseErrors and SemanticErrors, not just text, so callers (validators,
// tooling) can report positions without re-parsing the message. The message is built from those same
// errors so the text and the data cannot disagree. The error-less constructors exist for the standard
// exception shape and leave RoutePattern empty.
#endregion

namespace TimeWarp.Nuru;

public class PatternException : Exception
{
  public string RoutePattern { get; }
  public IReadOnlyList<ParseError>? ParseErrors { get; }
  public IReadOnlyList<SemanticError>? SemanticErrors { get; }

  public PatternException()
  {
    RoutePattern = string.Empty;
  }

  public PatternException(string message)
    : base(message)
  {
    RoutePattern = string.Empty;
  }

  public PatternException(string message, Exception innerException)
    : base(message, innerException)
  {
    RoutePattern = string.Empty;
  }

  public PatternException
  (
    string routePattern,
    IReadOnlyList<ParseError>? parseErrors,
    IReadOnlyList<SemanticError>? semanticErrors
  ) : base(FormatMessage(routePattern, parseErrors, semanticErrors))
  {
    ArgumentNullException.ThrowIfNull(routePattern);
    if (parseErrors is null && semanticErrors is null)
      throw new ArgumentException("At least one of parseErrors or semanticErrors must be provided");

    RoutePattern = routePattern;
    ParseErrors = parseErrors;
    SemanticErrors = semanticErrors;
  }

  private static string FormatMessage
  (
    string routePattern,
    IReadOnlyList<ParseError>? parseErrors,
    IReadOnlyList<SemanticError>? semanticErrors
  )
  {
    List<string> allErrors = parseErrors?.Select(parseError => parseError.ToString()).ToList() ?? [];
    if (semanticErrors is not null)
      allErrors.AddRange(semanticErrors.Select(semanticError => semanticError.ToString()));

    return $"Invalid route pattern '{routePattern}': \n{string.Join("\n", allErrors)}";
  }
}
