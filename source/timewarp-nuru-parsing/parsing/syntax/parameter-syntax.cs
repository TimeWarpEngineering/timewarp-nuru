#region Purpose
// Syntax node for a parameter segment that captures a value from arguments.
#endregion

#region Design
// Forms: name, a typed count, an optional file, one-star catch-all, two-star raw catch-all, and a
// repeated value with a trailing star inside options. IsRaw takes every remaining token unchanged.
#endregion

namespace TimeWarp.Nuru;

internal record ParameterSyntax
(
  string Name,
  bool IsCatchAll = false,
  bool IsOptional = false,
  bool IsRepeated = false,
  string? Type = null,
  string? Description = null,
  bool IsRaw = false
) : SegmentSyntax
{
  public override string ToString()
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append("Parameter: name='").Append(Name).Append('\'');
    if (IsCatchAll) stringBuilder.Append(", catchAll=true");
    if (IsRaw) stringBuilder.Append(", raw=true");
    if (IsOptional) stringBuilder.Append(", optional=true");
    if (IsRepeated) stringBuilder.Append(", repeated=true");
    if (Type is not null) stringBuilder.Append(", type='").Append(Type).Append('\'');
    if (Description is not null) stringBuilder.Append(", desc='").Append(Description).Append('\'');
    return stringBuilder.ToString();
  }
}
