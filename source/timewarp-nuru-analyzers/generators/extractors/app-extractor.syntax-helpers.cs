#region Purpose
// Syntax tree lookup helpers and user using-directive extraction (AppExtractor partial).
#endregion

#region Design
// - Conditional and ref extension calls can still depend on the original imports.
// - FindContainingBlock returns only method-body blocks, skipping nested blocks (try, using, if), so
//   top-level statements need the CompilationUnit instead.
// - User usings are converted to global form for generated code; alias usings and usings already in the
//   default set are skipped.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static partial class AppExtractor
{
  private static BlockSyntax? FindContainingBlock(RoslynSyntaxNode syntaxNode)
  {
    RoslynSyntaxNode? currentSyntaxNode = syntaxNode.Parent;
    while (currentSyntaxNode is not null)
    {
      if (currentSyntaxNode is BlockSyntax blockSyntax)
      {
        if (blockSyntax.Parent is MethodDeclarationSyntax or
            LocalFunctionStatementSyntax or
            AccessorDeclarationSyntax or
            ConstructorDeclarationSyntax or
            DestructorDeclarationSyntax or
            OperatorDeclarationSyntax or
            ConversionOperatorDeclarationSyntax or
            AnonymousMethodExpressionSyntax or
            ParenthesizedLambdaExpressionSyntax or
            SimpleLambdaExpressionSyntax)
        {
          return blockSyntax;
        }
      }

      currentSyntaxNode = currentSyntaxNode.Parent;
    }

    return null;
  }

  private static bool IsInTopLevelStatement(RoslynSyntaxNode syntaxNode) =>
    syntaxNode.FirstAncestorOrSelf<GlobalStatementSyntax>() is not null;

  private static CompilationUnitSyntax? FindCompilationUnit(RoslynSyntaxNode syntaxNode)
  {
    RoslynSyntaxNode? currentSyntaxNode = syntaxNode.Parent;
    while (currentSyntaxNode is not null)
    {
      if (currentSyntaxNode is CompilationUnitSyntax compilationUnitSyntax)
        return compilationUnitSyntax;

      currentSyntaxNode = currentSyntaxNode.Parent;
    }

    return null;
  }

  private static ImmutableArray<string> ExtractUserUsings(CompilationUnitSyntax compilationUnitSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    ImmutableArray<string>.Builder usingsBuilder = ImmutableArray.CreateBuilder<string>();

    foreach (UsingDirectiveSyntax usingDirectiveSyntax in compilationUnitSyntax.Usings)
    {
      if (usingDirectiveSyntax.Alias is not null)
        continue;

      if (usingDirectiveSyntax.Name is not { } nameSyntax)
        continue;

      string namespaceName = LambdaBodyQualifier.Qualify(nameSyntax, semanticModel, cancellationToken).Trim();
      if (namespaceName.StartsWith("global::", StringComparison.Ordinal))
        namespaceName = namespaceName[8..];

      if (namespaceName.Length == 0 || DefaultUsings.Contains(namespaceName))
        continue;

      string globalUsing = usingDirectiveSyntax.StaticKeyword != default
        ? $"using static global::{namespaceName};"
        : $"using global::{namespaceName};";

      usingsBuilder.Add(globalUsing);
    }

    return usingsBuilder.ToImmutable();
  }
}
