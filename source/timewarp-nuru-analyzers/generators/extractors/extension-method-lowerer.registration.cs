#region Purpose
// Lifetime registration lowering and service/implementation type resolution (ExtensionMethodLowerer partial).
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ExtensionMethodLowerer
{
  private static bool TryAddLifetimeRegistration
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    Compilation compilation,
    IMethodSymbol enclosingMethodSymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    ServiceLifetime serviceLifetime,
    bool isTryAdd,
    string? collectionParameterName,
    List<ServiceDefinition> accumulator,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    if (HasUnlowerableArguments(invocationExpressionSyntax, collectionParameterName))
      return false;

    (ITypeSymbol? serviceTypeSymbol, ITypeSymbol? implementationTypeSymbol) = ResolveRegistrationTypes(
      invocationExpressionSyntax,
      semanticModel,
      compilation,
      enclosingMethodSymbol.ContainingAssembly,
      typeArgs,
      cancellationToken);

    if (serviceTypeSymbol is null || implementationTypeSymbol is null)
      return false;

    if (IsOpenGeneric(serviceTypeSymbol) || IsOpenGeneric(implementationTypeSymbol))
      return false;

    if (serviceTypeSymbol is not INamedTypeSymbol serviceNamedTypeSymbol || implementationTypeSymbol is not INamedTypeSymbol implementationNamedTypeSymbol)
      return false;

    string serviceTypeName = serviceNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string implementationTypeName = implementationNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (isTryAdd && AlreadyRegistered(accumulator, serviceTypeName))
      return true;

    ImmutableArray<string> constructorDeps = ServiceExtractor.GetConstructorDependencyTypes(implementationNamedTypeSymbol);
    ImmutableArray<ConstructorParameter> constructorParams = ServiceExtractor.GetConstructorParameters(implementationNamedTypeSymbol);
    bool isInternalType = !compilation.IsSymbolAccessibleWithin(implementationNamedTypeSymbol, compilation.Assembly);

    accumulator.Add(new ServiceDefinition(
      ServiceTypeName: serviceTypeName,
      ImplementationTypeName: implementationTypeName,
      ServiceLifetime: serviceLifetime,
      ConstructorDependencyTypesEquatableArray: constructorDeps,
      ConstructorParametersEquatableArray: constructorParams,
      IsFactoryRegistration: false,
      IsInternalType: isInternalType,
      RegistrationLocationInfo: LocationInfo.CreateFrom(userFacingLocation)));

    return true;
  }

  private static (ITypeSymbol? ServiceType, ITypeSymbol? ImplementationType) ResolveRegistrationTypes
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    Compilation compilation,
    IAssemblySymbol fallbackAssemblySymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    CancellationToken cancellationToken
  )
  {
    (string? serviceTypeName, string? implementationTypeName, INamedTypeSymbol? implementationNamedTypeSymbol) =
      ServiceExtractor.GetServiceTypesWithSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);

    ITypeSymbol? serviceTypeSymbol = ResolveType(
      serviceTypeName,
      GetTypeArgumentSyntax(invocationExpressionSyntax, 0),
      compilation,
      fallbackAssemblySymbol,
      typeArgs);

    ITypeSymbol? implementationTypeSymbol = implementationNamedTypeSymbol as ITypeSymbol;
    if (implementationTypeSymbol is ITypeParameterSymbol or null || implementationTypeSymbol.TypeKind == TypeKind.Error)
    {
      implementationTypeSymbol = ResolveType(
        implementationTypeName ?? serviceTypeName,
        GetTypeArgumentSyntax(invocationExpressionSyntax, 1) ?? GetTypeArgumentSyntax(invocationExpressionSyntax, 0),
        compilation,
        fallbackAssemblySymbol,
        typeArgs);
    }
    else
    {
      implementationTypeSymbol = SubstituteType(implementationTypeSymbol, typeArgs);
    }

    serviceTypeSymbol = serviceTypeSymbol is null ? null : SubstituteType(serviceTypeSymbol, typeArgs);
    if (implementationTypeSymbol is null && serviceTypeSymbol is not null)
      implementationTypeSymbol = serviceTypeSymbol;

    return (serviceTypeSymbol, implementationTypeSymbol);
  }

  private static ITypeSymbol? ResolveType
  (
    string? typeName,
    TypeSyntax? typeSyntax,
    Compilation compilation,
    IAssemblySymbol fallbackAssemblySymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs
  )
  {
    if (typeSyntax is IdentifierNameSyntax identifierNameSyntax
        && typeArgs.TryGetValue(identifierNameSyntax.Identifier.Text, out ITypeSymbol? fromMapTypeSymbol))
    {
      return fromMapTypeSymbol;
    }

    string? metadataName = typeSyntax is not null
      ? ToMetadataName(typeSyntax)
      : NormalizeMetadataName(typeName);

    if (metadataName is not null && typeArgs.TryGetValue(metadataName, out ITypeSymbol? mappedByNameTypeSymbol))
      return mappedByNameTypeSymbol;

    if (metadataName is not null)
    {
      INamedTypeSymbol? byMetadataNamedTypeSymbol = compilation.GetTypeByMetadataName(metadataName);
      if (byMetadataNamedTypeSymbol is not null)
        return byMetadataNamedTypeSymbol;

      INamedTypeSymbol? inAssemblyNamedTypeSymbol = FindTypeByMetadataOrName(fallbackAssemblySymbol.GlobalNamespace, metadataName);
      if (inAssemblyNamedTypeSymbol is not null)
        return inAssemblyNamedTypeSymbol;

      INamedTypeSymbol? inCompilationNamedTypeSymbol = FindTypeByMetadataOrName(compilation.GlobalNamespace, metadataName);
      if (inCompilationNamedTypeSymbol is not null)
        return inCompilationNamedTypeSymbol;
    }

    return null;
  }

  private static ITypeSymbol SubstituteType(ITypeSymbol typeSymbol, ImmutableDictionary<string, ITypeSymbol> typeArgs)
  {
    if (typeSymbol is ITypeParameterSymbol typeParameterSymbol
        && typeArgs.TryGetValue(typeParameterSymbol.Name, out ITypeSymbol? mappedTypeSymbol))
    {
      return mappedTypeSymbol;
    }

    return typeSymbol;
  }

  private static TypeSyntax? GetTypeArgumentSyntax(InvocationExpressionSyntax invocationExpressionSyntax, int index)
  {
    GenericNameSyntax? genericNameSyntax = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name as GenericNameSyntax,
      GenericNameSyntax gGenericNameSyntax => gGenericNameSyntax,
      _ => null
    };

    if (genericNameSyntax is null || genericNameSyntax.TypeArgumentList.Arguments.Count <= index)
      return null;

    return genericNameSyntax.TypeArgumentList.Arguments[index];
  }

  private static string? ToMetadataName(TypeSyntax typeSyntax)
  {
    return typeSyntax switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
      QualifiedNameSyntax qualifiedNameSyntax => $"{ToMetadataName(qualifiedNameSyntax.Left)}.{qualifiedNameSyntax.Right.Identifier.Text}",
      AliasQualifiedNameSyntax aliasQualifiedNameSyntax => ToMetadataName(aliasQualifiedNameSyntax.Name),
      GenericNameSyntax => null,
      NullableTypeSyntax nullableTypeSyntax => ToMetadataName(nullableTypeSyntax.ElementType),
      _ => NormalizeMetadataName(typeSyntax.ToString())
    };
  }

  private static string? NormalizeMetadataName(string? typeName)
  {
    if (string.IsNullOrWhiteSpace(typeName))
      return null;

    string trimmed = typeName.Trim();
    if (trimmed.StartsWith("global::", StringComparison.Ordinal))
      trimmed = trimmed[8..];

    if (trimmed.Contains('<', StringComparison.Ordinal))
      return null;

    return trimmed.Replace(" ", "", StringComparison.Ordinal);
  }

  private static INamedTypeSymbol? FindTypeByMetadataOrName(INamespaceSymbol namespaceSymbol, string name)
  {
    int lastDot = name.LastIndexOf('.', StringComparison.Ordinal);
    if (lastDot < 0)
    {
      ImmutableArray<INamedTypeSymbol> members = namespaceSymbol.GetTypeMembers(name);
      return members.FirstOrDefault(static eachNamedTypeSymbol => !eachNamedTypeSymbol.IsGenericType || eachNamedTypeSymbol.TypeArguments.All(static typeSymbol => typeSymbol.TypeKind != TypeKind.TypeParameter));
    }

    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
    {
      string display = namedTypeSymbol.ToDisplayString();
      if (string.Equals(display, name, StringComparison.Ordinal))
        return namedTypeSymbol;
    }

    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
    {
      INamedTypeSymbol? foundNamedTypeSymbol = FindTypeByMetadataOrName(childNamespaceSymbol, name);
      if (foundNamedTypeSymbol is not null)
        return foundNamedTypeSymbol;
    }

    return null;
  }
}
