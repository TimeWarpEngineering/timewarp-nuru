#region Purpose
// Locator for .WithName(...) calls.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class WithNameLocator
{
  private const string MethodName = "WithName";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    return memberAccessExpressionSyntax.Name.Identifier.ValueText == MethodName
        && invocationExpressionSyntax.ArgumentList.Arguments.Count == 1;
  }

  public static (InvocationExpressionSyntax Invocation, string Name)? Extract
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

    ArgumentSyntax? argumentSyntax = invocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault();
    if (argumentSyntax?.Expression is not LiteralExpressionSyntax literalExpressionSyntax)
      return null;

    if (literalExpressionSyntax.Token.Value is not string name)
      return null;

    return (invocationExpressionSyntax, name);
  }
}
