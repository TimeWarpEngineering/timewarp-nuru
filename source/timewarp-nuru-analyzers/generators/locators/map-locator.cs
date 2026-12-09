#region Purpose
// Locator for .Map("pattern") calls.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class MapLocator
{
  private const string MethodName = "Map";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    if (memberAccessExpressionSyntax.Name.Identifier.ValueText != MethodName)
      return false;

    return invocationExpressionSyntax.ArgumentList.Arguments.Count >= 1;
  }

  public static (InvocationExpressionSyntax Invocation, string Pattern)? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return null;

    if (methodSymbol.Name != MethodName)
      return null;

    ArgumentSyntax? patternArgumentSyntax = invocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault();
    if (patternArgumentSyntax?.Expression is not LiteralExpressionSyntax literalExpressionSyntax)
      return null;

    if (literalExpressionSyntax.Token.Value is not string pattern)
      return null;

    return (invocationExpressionSyntax, pattern);
  }
}
