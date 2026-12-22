#region Purpose
// EndpointExtractor partial: nested Handler extraction, filter interfaces and segment merging.
#endregion
#region Design
// An endpoint Handler constructor parameter is a service. IOptions<T> is the exception that
// delegate parameters already bind from configuration: the same [ConfigurationKey] or "Options"
// suffix rule, and the same IValidateOptions<T> lookup, are stored on the binding so the
// source-gen mediator container and UseDirectInvoke can build it. IOptionsSnapshot<T> and
// IOptionsMonitor<T> stay ordinary services and fail NURU050 when nothing registers them.
// - The nested Handler class is required. A referenced assembly's Handler must be accessible from this
//   compilation or generated code cannot name it.
// - CanConstructHandlerExplicitly is true only when generated code can build the handler as Microsoft DI
//   would: declared in this compilation, not abstract or generic, one public constructor of plain required
//   services. The mediator's reflection-activated registration is then swapped for an explicit `new` factory
//   so CA1812 in a consumer sees the handler instantiated.
// - Filter interfaces exclude mediator message and handler interfaces and System.* / Microsoft.* interfaces.
// - Pattern segments come first when merging; property segments that duplicate a pattern segment are dropped.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static HandlerDefinition? ExtractHandler
  (
    INamedTypeSymbol classNamedTypeSymbol,
    Compilation compilation,
    CancellationToken cancellationToken,
    bool hasOperation = false,
    EquatableArray<string> constructorArgumentsEquatableArray = default
  )
  {
    INamedTypeSymbol? handlerClassNamedTypeSymbol = FindNestedHandler(compilation, classNamedTypeSymbol);
    if (handlerClassNamedTypeSymbol is null)
    {
      return null;
    }

    string commandTypeName = classNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string handlerTypeName = handlerClassNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    ImmutableArray<ParameterBinding> constructorDeps = ExtractConstructorDependencies(handlerClassNamedTypeSymbol, compilation);

    HandlerReturnType handlerReturnType = InferReturnTypeFromInterfaces(classNamedTypeSymbol);
    ResponseShape responseShape = DescribeResponse(compilation, classNamedTypeSymbol);
    ImmutableArray<ParameterBinding> propertyBindings = BuildPropertyBindings(
      classNamedTypeSymbol,
      hasOperation,
      compilation,
      cancellationToken);

    return HandlerDefinition.ForCommand(
      commandTypeName: commandTypeName,
      nestedHandlerTypeName: handlerTypeName,
      propertyBindingsEquatableArray: propertyBindings,
      constructorDependenciesEquatableArray: constructorDeps,
      handlerReturnType: handlerReturnType) with
    {
      HandlerInterfaceName = responseShape.HandlerInterfaceName,
      ReturnsProblemPair = responseShape.ReturnsProblemPair,
      SuccessTypeName = responseShape.SuccessTypeName,
      RendererTypeName = responseShape.RendererTypeName,
      ConstructorArgumentsEquatableArray = constructorArgumentsEquatableArray,
      ProblemRendererTypeName = responseShape.ProblemRendererTypeName,
      SuccessResultValueKind = responseShape.SuccessResultValueKind,
      NestedHandlerFactoryConstructible = IsFactoryConstructible(compilation, classNamedTypeSymbol, handlerClassNamedTypeSymbol)
    };
  }

  private static bool IsFactoryConstructible(Compilation compilation, INamedTypeSymbol commandClassNamedTypeSymbol, INamedTypeSymbol handlerClassNamedTypeSymbol)
  {
    if (!IsDeclaredIn(compilation, handlerClassNamedTypeSymbol)
        || handlerClassNamedTypeSymbol.IsAbstract
        || handlerClassNamedTypeSymbol.IsGenericType
        || commandClassNamedTypeSymbol.IsGenericType)
    {
      return false;
    }

    IMethodSymbol[] publicConstructors =
    [
      .. handlerClassNamedTypeSymbol.InstanceConstructors.Where(methodSymbol => methodSymbol.DeclaredAccessibility == Accessibility.Public)
    ];

    if (publicConstructors.Length != 1)
      return false;

    return publicConstructors[0].Parameters.All
    (
      parameterSymbol => parameterSymbol.RefKind == RefKind.None && !parameterSymbol.IsOptional && !parameterSymbol.IsParams && !parameterSymbol.HasExplicitDefaultValue
    );
  }

  private static ImmutableArray<ParameterBinding> ExtractConstructorDependencies(
    INamedTypeSymbol handlerClassNamedTypeSymbol,
    Compilation compilation)
  {
    ImmutableArray<ParameterBinding>.Builder dependenciesBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();

    IMethodSymbol? constructorMethodSymbol = handlerClassNamedTypeSymbol.InstanceConstructors
      .FirstOrDefault(methodSymbol => methodSymbol.DeclaredAccessibility == Accessibility.Public);

    if (constructorMethodSymbol is null)
      return dependenciesBuilder.ToImmutable();

    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      string typeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      dependenciesBuilder.Add(HandlerExtractor.CreateServiceBinding(parameterSymbol, typeName, compilation));
    }

    return dependenciesBuilder.ToImmutable();
  }

  private static HandlerReturnType InferReturnTypeFromInterfaces(INamedTypeSymbol classNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in classNamedTypeSymbol.AllInterfaces)
    {
      if (!interfaceNamedTypeSymbol.IsGenericType || !IsMediatorInterface(interfaceNamedTypeSymbol))
        continue;

      if (interfaceNamedTypeSymbol.Name is not ("IQuery" or "ICommand" or "IIdempotentCommand"))
        continue;

      if (interfaceNamedTypeSymbol.TypeArguments.Length > 0)
      {
        ITypeSymbol resultTypeSymbol = interfaceNamedTypeSymbol.TypeArguments[0];
        string fullTypeName = resultTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string shortTypeName = resultTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        return HandlerReturnType.TaskOf(fullTypeName, shortTypeName, ResultValueKinds.Of(resultTypeSymbol));
      }
    }

    return HandlerReturnType.TaskHandlerReturnType;
  }

  private static ImmutableArray<InterfaceImplementationDefinition> ExtractFilterInterfaces(INamedTypeSymbol classNamedTypeSymbol)
  {
    ImmutableArray<InterfaceImplementationDefinition>.Builder filterInterfacesBuilder =
      ImmutableArray.CreateBuilder<InterfaceImplementationDefinition>();

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in classNamedTypeSymbol.AllInterfaces)
    {
      if (IsMediatorInterface(interfaceNamedTypeSymbol))
        continue;

      if (IsCommonDotNetInterface(interfaceNamedTypeSymbol))
        continue;

      string fullTypeName = interfaceNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      filterInterfacesBuilder.Add(new InterfaceImplementationDefinition(
        FullInterfaceTypeName: fullTypeName,
        PropertiesEquatableArray: []));
    }

    return filterInterfacesBuilder.ToImmutable();
  }

  private static bool IsCommonDotNetInterface(INamedTypeSymbol interfaceNamedTypeSymbol)
  {
    string? containingNamespace = interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString();

    if (containingNamespace?.StartsWith("System", StringComparison.Ordinal) == true)
      return true;

    if (containingNamespace?.StartsWith("Microsoft", StringComparison.Ordinal) == true)
      return true;

    return false;
  }

  private static ImmutableArray<SegmentDefinition> MergeSegments
  (
    ImmutableArray<SegmentDefinition> patternSegments,
    ImmutableArray<SegmentDefinition> propertySegments
  )
  {
    if (propertySegments.Length == 0)
      return patternSegments;

    if (patternSegments.Length == 0)
      return propertySegments;

    ImmutableArray<SegmentDefinition>.Builder mergedBuilder = ImmutableArray.CreateBuilder<SegmentDefinition>();
    mergedBuilder.AddRange(patternSegments);

    HashSet<string> existingNames = [];

    foreach (SegmentDefinition segmentDefinition in patternSegments)
    {
      if (segmentDefinition is ParameterDefinition parameterDefinition)
        existingNames.Add(parameterDefinition.Name.ToLowerInvariant());
      else if (segmentDefinition is OptionDefinition optionDefinition)
        existingNames.Add((optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "").ToLowerInvariant());
    }

    foreach (SegmentDefinition segmentDefinition in propertySegments)
    {
      string name = segmentDefinition switch
      {
        ParameterDefinition parameterDefinition => parameterDefinition.Name.ToLowerInvariant(),
        OptionDefinition optionDefinition => (optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "").ToLowerInvariant(),
        _ => ""
      };

      if (!string.IsNullOrEmpty(name) && !existingNames.Contains(name))
        mergedBuilder.Add(segmentDefinition);
    }

    return mergedBuilder.ToImmutable();
  }
}
