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

  internal static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) GetServiceTypesWithSymbol
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  ) => ExtractServiceTypesWithSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);

  private static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) ExtractServiceTypesWithSymbol
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      if (methodSymbol.IsGenericMethod && methodSymbol.TypeArguments.Length >= 1)
      {
        ITypeSymbol serviceTypeSymbol = methodSymbol.TypeArguments[0];
        string serviceType = serviceTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        INamedTypeSymbol? implNamedTypeSymbol = null;
        string? implType = null;

        if (methodSymbol.TypeArguments.Length > 1)
        {
          ITypeSymbol implTypeSymbol = methodSymbol.TypeArguments[1];
          implType = implTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          implNamedTypeSymbol = implTypeSymbol as INamedTypeSymbol;
        }
        else
        {
          implNamedTypeSymbol = serviceTypeSymbol as INamedTypeSymbol;
        }

        return (serviceType, implType, implNamedTypeSymbol);
      }

      ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
      if (argumentListSyntax?.Arguments.Count >= 1)
      {
        (string? serviceType, INamedTypeSymbol? _) = ExtractTypeOfArgumentWithSymbol(argumentListSyntax.Arguments[0].Expression, semanticModel, cancellationToken);
        (string? implType, INamedTypeSymbol? implNamedTypeSymbol) = argumentListSyntax.Arguments.Count > 1
          ? ExtractTypeOfArgumentWithSymbol(argumentListSyntax.Arguments[1].Expression, semanticModel, cancellationToken)
          : (null, null);

        return (serviceType, implType, implNamedTypeSymbol);
      }
    }

    return ExtractServiceTypesSyntactically(invocationExpressionSyntax, semanticModel, cancellationToken);
  }

  private static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) ExtractServiceTypesSyntactically
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    GenericNameSyntax? genericNameSyntax = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name as GenericNameSyntax,
      GenericNameSyntax gGenericNameSyntax => gGenericNameSyntax,
      _ => null
    };

    if (genericNameSyntax?.TypeArgumentList.Arguments.Count is null or 0)
      return (null, null, null);

    TypeArgumentListSyntax typeArgumentListSyntax = genericNameSyntax.TypeArgumentList;

    TypeSyntax serviceTypeSyntax = typeArgumentListSyntax.Arguments[0];
    ITypeSymbol? serviceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, serviceTypeSyntax, cancellationToken);

    string? serviceType = serviceTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (serviceType is null)
      return (null, null, null);

    string? implType = null;
    INamedTypeSymbol? implNamedTypeSymbol = null;

    if (typeArgumentListSyntax.Arguments.Count > 1)
    {
      TypeSyntax implTypeSyntax = typeArgumentListSyntax.Arguments[1];
      ITypeSymbol? implTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, implTypeSyntax, cancellationToken);
      implType = implTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      implNamedTypeSymbol = implTypeSymbol as INamedTypeSymbol;
    }
    else
    {
      implNamedTypeSymbol = serviceTypeSymbol as INamedTypeSymbol;
    }

    return (serviceType, implType, implNamedTypeSymbol);
  }

  private static (string? ServiceType, string? ImplementationType) ExtractServiceTypes
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    (string? serviceType, string? implType, INamedTypeSymbol? _) = ExtractServiceTypesWithSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);
    return (serviceType, implType);
  }

  private static (string? TypeName, INamedTypeSymbol? TypeSymbol) ExtractTypeOfArgumentWithSymbol
  (
    ExpressionSyntax expressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (expressionSyntax is TypeOfExpressionSyntax typeOfExpressionSyntax)
    {
      TypeInfo typeInfo = semanticModel.GetTypeInfo(typeOfExpressionSyntax.Type, cancellationToken);
      if (typeInfo.Type is not null)
      {
        return (
          typeInfo.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          typeInfo.Type as INamedTypeSymbol);
      }
    }

    return (null, null);
  }

  private static string? ExtractTypeOfArgument
  (
    ExpressionSyntax expressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    (string? typeName, INamedTypeSymbol? _) = ExtractTypeOfArgumentWithSymbol(expressionSyntax, semanticModel, cancellationToken);
    return typeName;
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
