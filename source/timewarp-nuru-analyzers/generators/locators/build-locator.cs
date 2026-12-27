#region Purpose
// Locator for .Build() calls on the app builder.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class BuildLocator
{
  private const string MethodName = "Build";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    return memberAccessExpressionSyntax.Name.Identifier.ValueText == MethodName
        && invocationExpressionSyntax.ArgumentList.Arguments.Count == 0;
  }

  public static bool IsConfirmedBuildCall
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (!IsPotentialMatch(invocationExpressionSyntax))
      return false;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return false;

    if (methodSymbol.Name != MethodName)
      return false;

    if (methodSymbol.ReturnType.Name != "NuruApp")
      return false;

    return true;
  }
}
