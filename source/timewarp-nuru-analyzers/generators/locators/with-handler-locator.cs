#region Purpose
// Locator for .WithHandler(...) calls.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class WithHandlerLocator
{
  private const string MethodName = "WithHandler";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    if (memberAccessExpressionSyntax.Name.Identifier.ValueText != MethodName)
      return false;

    return invocationExpressionSyntax.ArgumentList.Arguments.Count == 1;
  }

  public static (InvocationExpressionSyntax Invocation, ExpressionSyntax Handler)? Extract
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

    ArgumentSyntax? handlerArgumentSyntax = invocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault();
    if (handlerArgumentSyntax is null)
      return null;

    return (invocationExpressionSyntax, handlerArgumentSyntax.Expression);
  }
}
