#region Purpose
// Locator for [Parameter] attributed properties.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class ParameterAttributeLocator
{
  private const string AttributeName = "Parameter";
  private const string AttributeFullName = "ParameterAttribute";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not PropertyDeclarationSyntax propertyDeclarationSyntax)
      return false;

    if (propertyDeclarationSyntax.AttributeLists.Count == 0)
      return false;

    foreach (AttributeListSyntax attributeListSyntax in propertyDeclarationSyntax.AttributeLists)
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

  public static PropertyDeclarationSyntax? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not PropertyDeclarationSyntax propertyDeclarationSyntax)
      return null;

    foreach (AttributeListSyntax attributeListSyntax in propertyDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(attributeSyntax, cancellationToken);

        if (symbolInfo.Symbol is IMethodSymbol constructorMethodSymbol)
        {
          if (constructorMethodSymbol.ContainingType.Name == AttributeFullName)
            return propertyDeclarationSyntax;
        }
      }
    }

    return null;
  }
}
