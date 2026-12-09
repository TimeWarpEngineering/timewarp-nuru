#region Purpose
// Root syntax node representing a complete route pattern.
#endregion

namespace TimeWarp.Nuru;

internal record Syntax(IReadOnlyList<SegmentSyntax> Segments) : SyntaxNode;
