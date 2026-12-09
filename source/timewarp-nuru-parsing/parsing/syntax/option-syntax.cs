#region Purpose
// Syntax node for an option segment of a route pattern.
#endregion

#region Design
// Forms: --verbose, -v, a value-taking option such as config with a mode parameter, and an optional
// flag marked with a question mark. Description comes from the pipe syntax.
#endregion

namespace TimeWarp.Nuru;

internal record OptionSyntax
(
  string? LongForm = null,
  string? ShortForm = null,
  string? Description = null,
  ParameterSyntax? ParameterSyntax = null,
  bool IsOptional = false
) : SegmentSyntax
{
  public override string ToString()
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append("Option:");
    if (LongForm is not null) stringBuilder.Append(" longName='").Append(LongForm).Append('\'');
    if (ShortForm is not null) stringBuilder.Append(" shortName='").Append(ShortForm).Append('\'');
    if (IsOptional) stringBuilder.Append(" optional=true");
    if (ParameterSyntax is not null) stringBuilder.Append(" hasParam=true");
    if (Description is not null) stringBuilder.Append(" desc='").Append(Description).Append('\'');
    return stringBuilder.ToString();
  }
}
