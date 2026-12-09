#region Purpose
// Route matcher for a literal segment that must match exactly.
#endregion

#region Design
// Matching is ordinal and case-sensitive, like the source-generated matcher path.
#endregion

namespace TimeWarp.Nuru;

public class LiteralMatcher : RouteMatcher
{
  public string Value { get; }

  public LiteralMatcher(string value)
  {
    Value = value ?? throw new ArgumentNullException(nameof(value));
  }

  public override bool TryMatch(string arg, out string? extractedValue)
  {
    extractedValue = null;
    return string.Equals(arg, Value, StringComparison.Ordinal);
  }

  public override string ToDisplayString() => Value;
}
