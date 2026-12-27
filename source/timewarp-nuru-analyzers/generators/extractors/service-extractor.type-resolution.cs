#region Purpose
// ServiceExtractor partial: service and implementation type resolution from registration invocations.
#endregion

#region Design
// - The accessibility rule for implementation types must match ExtensionMethodLowerer: generated code
//   compiles into the same assembly, so an internal type declared in this compilation (or exposed by
//   [InternalsVisibleTo]) is accessible; a private nested type or an internal type from another assembly is
//   not.
// - When semantic resolution fails (for example a missing using for an extension method), type names are
//   extracted syntactically from the generic arguments; a single type argument means service and
//   implementation are the same.
// - The implementation symbol is needed to extract constructor dependencies and check accessibility.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  private static bool IsInternalType(INamedTypeSymbol namedTypeSymbol, Compilation compilation) =>
    !compilation.IsSymbolAccessibleWithin(namedTypeSymbol, compilation.Assembly);

  internal static (ITypeSymbol? ServiceType, ITypeSymbol? ImplementationType) GetServiceTypesWithSymbol
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken).Symbol is IMethodSymbol methodSymbol
        && methodSymbol.TypeArguments.Length > 0)
    {
      ImmutableArray<ITypeSymbol> types = methodSymbol.TypeArguments;
      return (types[0], types.Length > 1 ? types[1] : types[0]);
    }

    GenericNameSyntax? genericNameSyntax = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name as GenericNameSyntax,
      GenericNameSyntax simpleGenericNameSyntax => simpleGenericNameSyntax,
      _ => null
    };

    if (genericNameSyntax is not null)
    {
      SeparatedSyntaxList<TypeSyntax> typeSeparatedSyntaxList = genericNameSyntax.TypeArgumentList.Arguments;
      ITypeSymbol? serviceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, typeSeparatedSyntaxList[0], cancellationToken);
      return (serviceTypeSymbol, typeSeparatedSyntaxList.Count > 1
        ? TypeSyntaxResolver.ResolveType(semanticModel, typeSeparatedSyntaxList[1], cancellationToken)
        : serviceTypeSymbol);
    }

    TypeOfExpressionSyntax[] typeArguments = [.. invocationExpressionSyntax.ArgumentList.Arguments
      .Select(static argumentSyntax => argumentSyntax.Expression).OfType<TypeOfExpressionSyntax>()];
    if (typeArguments.Length == 0)
      return (null, null);

    ITypeSymbol? typeOfServiceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, typeArguments[0].Type, cancellationToken);
    return (typeOfServiceTypeSymbol, typeArguments.Length > 1
      ? TypeSyntaxResolver.ResolveType(semanticModel, typeArguments[1].Type, cancellationToken)
      : typeOfServiceTypeSymbol);
  }

  internal static string? GetInvocationMethodName(InvocationExpressionSyntax invocationExpressionSyntax)
    => GetMethodName(invocationExpressionSyntax);

  private static string? GetMethodName(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    return invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name switch
      {
        GenericNameSyntax genericNameSyntax => genericNameSyntax.Identifier.Text,
        IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
        _ => null
      },
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
      GenericNameSyntax genericNameSyntax => genericNameSyntax.Identifier.Text,
      _ => null
    };
  }
}
