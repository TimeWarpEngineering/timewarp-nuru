#region Purpose
// Reads IRouteTypeConverter.ConstraintAlias and TargetType from a converter's source at compile time.
#endregion

#region Design
// The generator cannot run a converter, so it reads the property bodies instead: an expression body
// (`=> "point"`), an auto-property initializer (`{ get; } = "point"`), or a getter that is a single
// expression or a single `return`. ConstraintAlias must be a compile-time constant string (a literal or
// a const); TargetType must be `typeof(X)`. Anything else reads as unknown, so the alias stays null and
// a route that uses it reports NURU_S010 instead of emitting code that does not compile.
// The property is looked up on the converter type and its base types, including an explicit
// IRouteTypeConverter implementation. A converter from a referenced assembly has no syntax and reads
// as unknown.
// - A property found on a type but not readable stops the lookup: it never falls through to a base type's
//   value.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private const string ConstraintAliasPropertyName = "ConstraintAlias";
  private const string TargetTypePropertyName = "TargetType";

  private string? ReadConverterConstraintAlias(INamedTypeSymbol converterNamedTypeSymbol)
  {
    if (FindConverterPropertyExpression(converterNamedTypeSymbol, ConstraintAliasPropertyName) is not { } found)
      return null;

    Optional<object?> constantOptional = found.Model.GetConstantValue(found.Expression, CancellationToken);
    return constantOptional.HasValue && constantOptional.Value is string alias && alias.Length > 0 ? alias : null;
  }

  private string? ReadConverterTargetTypeName(INamedTypeSymbol converterNamedTypeSymbol)
  {
    if (FindConverterPropertyExpression(converterNamedTypeSymbol, TargetTypePropertyName) is not { } found)
      return null;

    if (found.Expression is not TypeOfExpressionSyntax typeOfExpressionSyntax)
      return null;

    ITypeSymbol? targetTypeSymbol = TypeSyntaxResolver.ResolveType(found.Model, typeOfExpressionSyntax.Type, CancellationToken);
    if (targetTypeSymbol is null || targetTypeSymbol.TypeKind == TypeKind.TypeParameter)
      return null;

    return targetTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private (ExpressionSyntax Expression, SemanticModel Model)? FindConverterPropertyExpression
  (
    INamedTypeSymbol converterNamedTypeSymbol,
    string propertyName
  )
  {
    for (INamedTypeSymbol? namedTypeSymbol = converterNamedTypeSymbol; namedTypeSymbol is not null; namedTypeSymbol = namedTypeSymbol.BaseType)
    {
      foreach (ISymbol memberSymbol in namedTypeSymbol.GetMembers())
      {
        if (memberSymbol is not IPropertySymbol propertySymbol || !IsConverterProperty(propertySymbol, propertyName))
          continue;

        foreach (SyntaxReference syntaxReference in propertySymbol.DeclaringSyntaxReferences)
        {
          if (syntaxReference.GetSyntax(CancellationToken) is not PropertyDeclarationSyntax propertyDeclarationSyntax)
            continue;

          ExpressionSyntax? expressionSyntax = GetPropertyValueExpression(propertyDeclarationSyntax);
          if (expressionSyntax is null)
            continue;

          SemanticModel semanticModel = propertyDeclarationSyntax.SyntaxTree == SemanticModel.SyntaxTree
            ? SemanticModel
            : SemanticModel.Compilation.GetSemanticModel(propertyDeclarationSyntax.SyntaxTree);
          return (expressionSyntax, semanticModel);
        }

        return null;
      }
    }

    return null;
  }

  private static bool IsConverterProperty(IPropertySymbol propertySymbol, string propertyName)
  {
    if (string.Equals(propertySymbol.Name, propertyName, StringComparison.Ordinal))
      return true;

    foreach (IPropertySymbol implementedPropertySymbol in propertySymbol.ExplicitInterfaceImplementations)
    {
      if (string.Equals(implementedPropertySymbol.Name, propertyName, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  private static ExpressionSyntax? GetPropertyValueExpression(PropertyDeclarationSyntax propertyDeclarationSyntax)
  {
    if (propertyDeclarationSyntax.ExpressionBody is { } bodyArrowExpressionClauseSyntax)
      return bodyArrowExpressionClauseSyntax.Expression;

    if (propertyDeclarationSyntax.Initializer is { } initializerEqualsValueClauseSyntax)
      return initializerEqualsValueClauseSyntax.Value;

    AccessorDeclarationSyntax? getterAccessorDeclarationSyntax = propertyDeclarationSyntax.AccessorList?.Accessors
      .FirstOrDefault(static accessorDeclarationSyntax => accessorDeclarationSyntax.IsKind(SyntaxKind.GetAccessorDeclaration));
    if (getterAccessorDeclarationSyntax is null)
      return null;

    if (getterAccessorDeclarationSyntax.ExpressionBody is { } getterArrowExpressionClauseSyntax)
      return getterArrowExpressionClauseSyntax.Expression;

    if (getterAccessorDeclarationSyntax.Body is { Statements: [ReturnStatementSyntax { Expression: { } returnedExpressionSyntax }] })
      return returnedExpressionSyntax;

    return null;
  }
}
