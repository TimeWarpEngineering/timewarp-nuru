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

  private string? ReadConverterConstraintAlias(INamedTypeSymbol converterType)
  {
    if (FindConverterPropertyExpression(converterType, ConstraintAliasPropertyName) is not { } found)
      return null;

    Optional<object?> constant = found.Model.GetConstantValue(found.Expression, CancellationToken);
    return constant.HasValue && constant.Value is string alias && alias.Length > 0 ? alias : null;
  }

  private string? ReadConverterTargetTypeName(INamedTypeSymbol converterType)
  {
    if (FindConverterPropertyExpression(converterType, TargetTypePropertyName) is not { } found)
      return null;

    if (found.Expression is not TypeOfExpressionSyntax typeOf)
      return null;

    ITypeSymbol? targetType = TypeSyntaxResolver.ResolveType(found.Model, typeOf.Type, CancellationToken);
    if (targetType is null || targetType.TypeKind == TypeKind.TypeParameter)
      return null;

    return targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private (ExpressionSyntax Expression, SemanticModel Model)? FindConverterPropertyExpression
  (
    INamedTypeSymbol converterType,
    string propertyName
  )
  {
    for (INamedTypeSymbol? type = converterType; type is not null; type = type.BaseType)
    {
      foreach (ISymbol member in type.GetMembers())
      {
        if (member is not IPropertySymbol property || !IsConverterProperty(property, propertyName))
          continue;

        foreach (SyntaxReference reference in property.DeclaringSyntaxReferences)
        {
          if (reference.GetSyntax(CancellationToken) is not PropertyDeclarationSyntax declaration)
            continue;

          ExpressionSyntax? expression = GetPropertyValueExpression(declaration);
          if (expression is null)
            continue;

          SemanticModel model = declaration.SyntaxTree == SemanticModel.SyntaxTree
            ? SemanticModel
            : SemanticModel.Compilation.GetSemanticModel(declaration.SyntaxTree);
          return (expression, model);
        }

        return null;
      }
    }

    return null;
  }

  private static bool IsConverterProperty(IPropertySymbol property, string propertyName)
  {
    if (string.Equals(property.Name, propertyName, StringComparison.Ordinal))
      return true;

    foreach (IPropertySymbol implemented in property.ExplicitInterfaceImplementations)
    {
      if (string.Equals(implemented.Name, propertyName, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  private static ExpressionSyntax? GetPropertyValueExpression(PropertyDeclarationSyntax declaration)
  {
    if (declaration.ExpressionBody is { } expressionBody)
      return expressionBody.Expression;

    if (declaration.Initializer is { } initializer)
      return initializer.Value;

    AccessorDeclarationSyntax? getter = declaration.AccessorList?.Accessors
      .FirstOrDefault(static a => a.IsKind(SyntaxKind.GetAccessorDeclaration));
    if (getter is null)
      return null;

    if (getter.ExpressionBody is { } getterExpression)
      return getterExpression.Expression;

    if (getter.Body is { Statements: [ReturnStatementSyntax { Expression: { } returned }] })
      return returned;

    return null;
  }
}
