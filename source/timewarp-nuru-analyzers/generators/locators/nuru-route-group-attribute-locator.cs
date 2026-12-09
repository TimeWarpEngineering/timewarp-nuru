#region Purpose
// Locator for [NuruRouteGroup] endpoint base classes.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class NuruRouteGroupAttributeLocator
{
  private const string AttributeName = "NuruRouteGroup";
  private const string AttributeFullName = "NuruRouteGroupAttribute";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not ClassDeclarationSyntax classDeclarationSyntax)
      return false;

    if (classDeclarationSyntax.AttributeLists.Count == 0)
      return false;

    foreach (AttributeListSyntax attributeListSyntax in classDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        string? name = attributeSyntax.Name switch
        {
          IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.ValueText,
          QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Right.Identifier.ValueText,
          _ => null
        };

        if (name == AttributeName || name == AttributeFullName)
          return true;
      }
    }

    return false;
  }

  public static ClassDeclarationSyntax? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not ClassDeclarationSyntax classDeclarationSyntax)
      return null;

    foreach (AttributeListSyntax attributeListSyntax in classDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(attributeSyntax, cancellationToken);

        if (symbolInfo.Symbol is IMethodSymbol constructorMethodSymbol)
        {
          if (constructorMethodSymbol.ContainingType.Name == AttributeFullName)
            return classDeclarationSyntax;
        }
      }
    }

    return null;
  }
}
