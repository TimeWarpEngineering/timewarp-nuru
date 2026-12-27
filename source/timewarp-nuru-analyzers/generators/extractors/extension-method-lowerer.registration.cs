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
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    ServiceLifetime serviceLifetime,
    bool isTryAdd,
    string? collectionParameterName,
    List<ServiceDefinition> accumulator,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    if (ServiceExtractor.GetRegistrationKind(invocationExpressionSyntax, semanticModel, cancellationToken, collectionParameterName) != ServiceRegistrationKind.Type)
      return false;

    (ITypeSymbol? serviceTypeSymbol, ITypeSymbol? implementationTypeSymbol) =
      ServiceExtractor.GetServiceTypesWithSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);
    if (serviceTypeSymbol is null or IErrorTypeSymbol || implementationTypeSymbol is null or IErrorTypeSymbol)
      return false;

    serviceTypeSymbol = SubstituteType(serviceTypeSymbol, typeArgs);
    implementationTypeSymbol = SubstituteType(implementationTypeSymbol, typeArgs);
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
      IsInternalType: isInternalType,
      RegistrationLocationInfo: LocationInfo.CreateFrom(userFacingLocation)));

    return true;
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
}
