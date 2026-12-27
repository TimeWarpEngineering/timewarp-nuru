#region Purpose
// Locator for NuruApp.CreateBuilder(...) calls.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class CreateBuilderLocator
{
  private const string MethodName = "CreateBuilder";
  private const string TypeName = "NuruApp";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    if (memberAccessExpressionSyntax.Name.Identifier.ValueText != MethodName)
      return false;

    if (memberAccessExpressionSyntax.Expression is IdentifierNameSyntax identifierNameSyntax)
      return identifierNameSyntax.Identifier.ValueText == TypeName;

    return false;
  }
}
