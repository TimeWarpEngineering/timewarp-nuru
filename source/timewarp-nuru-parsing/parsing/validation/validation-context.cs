#region Purpose
// Metadata collected during semantic validation of a route pattern.
#endregion

#region Design
// Parameters are grouped by name, covering both positional parameters and parameters inside options,
// so the validator can detect duplicates in one lookup.
#endregion

namespace TimeWarp.Nuru;

internal sealed class ValidationContext
{
  public Dictionary<string, List<SegmentSyntax>> ParametersByName { get; } = [];
  public List<ParameterSyntax> Parameters { get; } = [];
  public List<OptionSyntax> Options { get; } = [];
  public List<LiteralSyntax> Literals { get; } = [];
  public List<SegmentSyntax> AllSegments { get; } = [];
  public int? EndOfOptionsIndex { get; set; }
  public bool HasOptionalParameters { get; set; }
  public bool HasCatchAllParameter { get; set; }
}
