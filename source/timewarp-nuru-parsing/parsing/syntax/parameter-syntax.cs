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
    StringBuilder sb = new();
    sb.Append("Parameter: name='").Append(Name).Append('\'');
    if (IsCatchAll) sb.Append(", catchAll=true");
    if (IsRaw) sb.Append(", raw=true");
    if (IsOptional) sb.Append(", optional=true");
    if (IsRepeated) sb.Append(", repeated=true");
    if (Type is not null) sb.Append(", type='").Append(Type).Append('\'');
    if (Description is not null) sb.Append(", desc='").Append(Description).Append('\'');
    return sb.ToString();
  }
}
