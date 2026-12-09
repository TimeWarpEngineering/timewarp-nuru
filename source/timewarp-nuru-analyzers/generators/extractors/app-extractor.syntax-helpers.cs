#region Purpose
// Syntax tree lookup helpers and user using-directive extraction (AppExtractor partial).
#endregion

#region Design
// - FindContainingBlock returns only method-body blocks, skipping nested blocks (try, using, if), so
//   top-level statements need the CompilationUnit instead.
// - User usings are converted to global form for generated code; alias usings and usings already in the
//   default set are skipped.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static partial class AppExtractor
{
  private static BlockSyntax? FindContainingBlock(RoslynSyntaxNode node)
  {
    RoslynSyntaxNode? current = node.Parent;
    while (current is not null)
    {
      if (current is BlockSyntax block)
      {
        if (block.Parent is MethodDeclarationSyntax or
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
          return block;
        }
      }

      current = current.Parent;
    }

    return null;
  }

  private static bool IsInTopLevelStatement(RoslynSyntaxNode node) =>
    node.FirstAncestorOrSelf<GlobalStatementSyntax>() is not null;

  private static CompilationUnitSyntax? FindCompilationUnit(RoslynSyntaxNode node)
  {
    RoslynSyntaxNode? current = node.Parent;
    while (current is not null)
    {
      if (current is CompilationUnitSyntax compilationUnit)
        return compilationUnit;

      current = current.Parent;
    }

    return null;
  }

  private static ImmutableArray<string> ExtractUserUsings(CompilationUnitSyntax compilationUnit)
  {
    ImmutableArray<string>.Builder usings = ImmutableArray.CreateBuilder<string>();

    foreach (UsingDirectiveSyntax usingDirective in compilationUnit.Usings)
    {
      if (usingDirective.Alias is not null)
        continue;

      string? namespaceName = usingDirective.Name?.ToString();
      if (string.IsNullOrEmpty(namespaceName))
        continue;

      if (DefaultUsings.Contains(namespaceName))
        continue;

      string globalUsing = usingDirective.StaticKeyword != default
        ? $"using static global::{namespaceName};"
        : $"using global::{namespaceName};";

      usings.Add(globalUsing);
    }

    return usings.ToImmutable();
  }
}
