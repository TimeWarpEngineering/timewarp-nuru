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
  private static bool IsInternalType(INamedTypeSymbol type, Compilation compilation) =>
    !compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);

  internal static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) GetServiceTypesWithSymbol
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  ) => ExtractServiceTypesWithSymbol(invocation, semanticModel, cancellationToken);

  private static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) ExtractServiceTypesWithSymbol
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocation, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      if (methodSymbol.IsGenericMethod && methodSymbol.TypeArguments.Length >= 1)
      {
        ITypeSymbol serviceTypeSymbol = methodSymbol.TypeArguments[0];
        string serviceType = serviceTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        INamedTypeSymbol? implSymbol = null;
        string? implType = null;

        if (methodSymbol.TypeArguments.Length > 1)
        {
          ITypeSymbol implTypeSymbol = methodSymbol.TypeArguments[1];
          implType = implTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          implSymbol = implTypeSymbol as INamedTypeSymbol;
        }
        else
        {
          implSymbol = serviceTypeSymbol as INamedTypeSymbol;
        }

        return (serviceType, implType, implSymbol);
      }

      ArgumentListSyntax? args = invocation.ArgumentList;
      if (args?.Arguments.Count >= 1)
      {
        (string? serviceType, INamedTypeSymbol? _) = ExtractTypeOfArgumentWithSymbol(args.Arguments[0].Expression, semanticModel, cancellationToken);
        (string? implType, INamedTypeSymbol? implSymbol) = args.Arguments.Count > 1
          ? ExtractTypeOfArgumentWithSymbol(args.Arguments[1].Expression, semanticModel, cancellationToken)
          : (null, null);

        return (serviceType, implType, implSymbol);
      }
    }

    return ExtractServiceTypesSyntactically(invocation, semanticModel, cancellationToken);
  }

  private static (string? ServiceType, string? ImplementationType, INamedTypeSymbol? ImplementationSymbol) ExtractServiceTypesSyntactically
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    GenericNameSyntax? genericName = invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name as GenericNameSyntax,
      GenericNameSyntax g => g,
      _ => null
    };

    if (genericName?.TypeArgumentList.Arguments.Count is null or 0)
      return (null, null, null);

    TypeArgumentListSyntax typeArgs = genericName.TypeArgumentList;

    TypeSyntax serviceTypeSyntax = typeArgs.Arguments[0];
    ITypeSymbol? serviceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, serviceTypeSyntax, cancellationToken);

    string? serviceType = serviceTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (serviceType is null)
      return (null, null, null);

    string? implType = null;
    INamedTypeSymbol? implSymbol = null;

    if (typeArgs.Arguments.Count > 1)
    {
      TypeSyntax implTypeSyntax = typeArgs.Arguments[1];
      ITypeSymbol? implTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, implTypeSyntax, cancellationToken);
      implType = implTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      implSymbol = implTypeSymbol as INamedTypeSymbol;
    }
    else
    {
      implSymbol = serviceTypeSymbol as INamedTypeSymbol;
    }

    return (serviceType, implType, implSymbol);
  }

  private static (string? ServiceType, string? ImplementationType) ExtractServiceTypes
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    (string? serviceType, string? implType, INamedTypeSymbol? _) = ExtractServiceTypesWithSymbol(invocation, semanticModel, cancellationToken);
    return (serviceType, implType);
  }

  private static (string? TypeName, INamedTypeSymbol? TypeSymbol) ExtractTypeOfArgumentWithSymbol
  (
    ExpressionSyntax expression,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (expression is TypeOfExpressionSyntax typeOfExpression)
    {
      TypeInfo typeInfo = semanticModel.GetTypeInfo(typeOfExpression.Type, cancellationToken);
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
    ExpressionSyntax expression,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    (string? typeName, INamedTypeSymbol? _) = ExtractTypeOfArgumentWithSymbol(expression, semanticModel, cancellationToken);
    return typeName;
  }

  internal static string? GetInvocationMethodName(InvocationExpressionSyntax invocation)
    => GetMethodName(invocation);

  private static string? GetMethodName(InvocationExpressionSyntax invocation)
  {
    return invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name switch
      {
        GenericNameSyntax generic => generic.Identifier.Text,
        IdentifierNameSyntax identifier => identifier.Identifier.Text,
        _ => null
      },
      IdentifierNameSyntax identifier => identifier.Identifier.Text,
      GenericNameSyntax generic => generic.Identifier.Text,
      _ => null
    };
  }
}
