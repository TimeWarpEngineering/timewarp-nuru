#region Purpose
// Syntax node for a literal segment that must match exactly.
#endregion

namespace TimeWarp.Nuru;

internal record LiteralSyntax(string Value) : SegmentSyntax
{
  public override string ToString() => $"Literal: '{Value}'";
}
