#region Purpose
// Runtime matcher for a declared option token (long form and optional alternate form).
#endregion

#region Design
// Matching is EXACT string equality against the declared forms, mirroring the
// source-generated matcher path. Short forms may be multi-character (-bl).
// POSIX-style flag grouping (-abc matching -a) was removed deliberately: it was
// undocumented, matched the short char ANYWHERE in the arg (-e matched -help),
// and conflicts with multi-char short options. If
// bundling is ever wanted, design it as an opt-in feature with validator support.
#endregion

namespace TimeWarp.Nuru;

public class OptionMatcher : RouteMatcher
{
  public string MatchPattern { get; }
  public bool ExpectsValue { get; }
  public string? ParameterName { get; }
  public string? AlternateForm { get; }
  public string? Description { get; }
  public bool IsOptional { get; }
  public bool IsRepeated { get; }
  public bool ParameterIsOptional { get; }

  public OptionMatcher
  (
    string matchPattern,
    bool expectsValue = false,
    string? parameterName = null,
    string? alternateForm = null,
    string? description = null,
    bool isOptional = false,
    bool isRepeated = false,
    bool parameterIsOptional = false
  )
  {
    MatchPattern = matchPattern ?? throw new ArgumentNullException(nameof(matchPattern));
    ExpectsValue = expectsValue;
    ParameterName = parameterName;
    AlternateForm = alternateForm;
    Description = description;
    IsOptional = isOptional;
    IsRepeated = isRepeated;
    ParameterIsOptional = parameterIsOptional;
  }

  public override bool TryMatch(string arg, out string? extractedValue)
  {
    ArgumentNullException.ThrowIfNull(arg);

    extractedValue = null;

    if (arg == MatchPattern)
      return true;

    if (AlternateForm is not null && arg == AlternateForm)
      return true;

    return false;
  }

  public override string ToDisplayString() => MatchPattern;
}
