#region Purpose
// Route matcher for a parameter segment that extracts a value.
#endregion

#region Design
// TryMatch accepts any argument: a parameter's type constraint is enforced during binding, not
// matching, so a type mismatch surfaces as a bind error rather than as "no route matched".
#endregion

namespace TimeWarp.Nuru;

public class ParameterMatcher : RouteMatcher
{
  public string Name { get; }
  public bool IsCatchAll { get; }
  public string? Constraint { get; }
  public string? Description { get; }
  public bool IsOptional { get; }
  public bool IsRaw { get; }

  public ParameterMatcher(string name, bool isCatchAll = false, string? constraint = null, string? description = null, bool isOptional = false, bool isRaw = false)
  {
    Name = name ?? throw new ArgumentNullException(nameof(name));
    IsCatchAll = isCatchAll;
    Constraint = constraint;
    Description = description;
    IsOptional = isOptional;
    IsRaw = isRaw;
  }

  public override bool TryMatch(string arg, out string? extractedValue)
  {
    extractedValue = arg;
    return true;
  }

  public override string ToDisplayString()
  {
    string result;
    if (IsRaw)
      result = "{**";
    else if (IsCatchAll)
      result = "{*";
    else
      result = "{";

    result += Name;
    if (IsOptional)
    {
      result += "?";
    }

    if (Constraint is not null)
    {
      result += ":" + Constraint;
    }

    result += "}";
    return result;
  }
}
