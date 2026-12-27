#region Purpose
// Bind syntax from another declaration using the semantic model that owns its tree.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class SemanticModelExtensions
{
  internal static SemanticModel ForNode(this SemanticModel semanticModel, Microsoft.CodeAnalysis.SyntaxNode syntaxNode) =>
    syntaxNode.SyntaxTree == semanticModel.SyntaxTree
      ? semanticModel
      : semanticModel.Compilation.GetSemanticModel(syntaxNode.SyntaxTree);
}
