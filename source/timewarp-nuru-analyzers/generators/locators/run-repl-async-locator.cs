#region Purpose
// Locator for app.RunReplAsync(...) call sites.
// This is used by the V2 generator to intercept RunReplAsync method calls.
#endregion

#region Design
// - Extract relies on the InterceptableLocation Roslyn API to build the intercept site.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class RunReplAsyncLocator
{
  private const string MethodName = "RunReplAsync";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    return memberAccessExpressionSyntax.Name.Identifier.ValueText == MethodName;
  }

  public static InterceptSiteModel? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return null;

    INamedTypeSymbol? containingNamedTypeSymbol = methodSymbol.ContainingType;
    if (containingNamedTypeSymbol?.Name != "NuruApp")
      return null;

    return InterceptSiteExtractor.Extract(generatorSyntaxContext.SemanticModel, invocationExpressionSyntax);
  }
}
