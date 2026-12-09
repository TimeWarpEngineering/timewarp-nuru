#region Purpose
// Shared category constants for the DiagnosticDescriptors partial class; the descriptors themselves
// live in the
// per-category partial files.
#endregion

#region Design
// - No diagnostics exist for closure (NURU002) or method-group (NURU003) handlers; handler generation is
//   skipped silently in those cases.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  internal const string SyntaxCategory = "RoutePattern.Syntax";
  internal const string SemanticCategory = "RoutePattern.Semantic";
}
