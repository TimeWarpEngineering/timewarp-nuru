#region Purpose
// Base class for route pattern segments (literals, parameters, options).
#endregion

#region Design
// Position and Length locate the segment in the original input, for error spans.
#endregion

namespace TimeWarp.Nuru;

public abstract record SegmentSyntax : SyntaxNode
{
  public int Position { get; init; }

  public int Length { get; init; }
}
