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
    INamedTypeSymbol classSymbol,
    Compilation compilation,
    CancellationToken cancellationToken,
    bool hasOperation = false,
    EquatableArray<string> constructorArguments = default
  )
  {
    INamedTypeSymbol? handlerClass = FindNestedHandler(compilation, classSymbol);
    if (handlerClass is null)
    {
      return null;
    }

    string commandTypeName = classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string handlerTypeName = handlerClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    ImmutableArray<ParameterBinding> constructorDeps = ExtractConstructorDependencies(handlerClass, compilation);

    HandlerReturnType returnType = InferReturnTypeFromInterfaces(classSymbol);
    ResponseShape shape = DescribeResponse(compilation, classSymbol);
    ImmutableArray<ParameterBinding> propertyBindings = BuildPropertyBindings(
      classSymbol,
      hasOperation,
      compilation,
      cancellationToken);

    return HandlerDefinition.ForCommand(
      commandTypeName: commandTypeName,
      nestedHandlerTypeName: handlerTypeName,
      propertyBindings: propertyBindings,
      constructorDependencies: constructorDeps,
      returnType: returnType) with
    {
      HandlerInterfaceName = shape.HandlerInterfaceName,
      ReturnsProblemPair = shape.ReturnsProblemPair,
      SuccessTypeName = shape.SuccessTypeName,
      RendererTypeName = shape.RendererTypeName,
      ConstructorArguments = constructorArguments,
      ProblemRendererTypeName = shape.ProblemRendererTypeName,
      SuccessValueKind = shape.SuccessValueKind,
      NestedHandlerFactoryConstructible = IsFactoryConstructible(compilation, classSymbol, handlerClass)
    };
  }

  private static bool IsFactoryConstructible(Compilation compilation, INamedTypeSymbol commandClass, INamedTypeSymbol handlerClass)
  {
    if (!IsDeclaredIn(compilation, handlerClass)
        || handlerClass.IsAbstract
        || handlerClass.IsGenericType
        || commandClass.IsGenericType)
    {
      return false;
    }

    IMethodSymbol[] publicConstructors =
    [
      .. handlerClass.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public)
    ];

    if (publicConstructors.Length != 1)
      return false;

    return publicConstructors[0].Parameters.All
    (
      p => p.RefKind == RefKind.None && !p.IsOptional && !p.IsParams && !p.HasExplicitDefaultValue
    );
  }

  private static ImmutableArray<ParameterBinding> ExtractConstructorDependencies(
    INamedTypeSymbol handlerClass,
    Compilation compilation)
  {
    ImmutableArray<ParameterBinding>.Builder deps = ImmutableArray.CreateBuilder<ParameterBinding>();

    IMethodSymbol? constructor = handlerClass.InstanceConstructors
      .FirstOrDefault(c => c.DeclaredAccessibility == Accessibility.Public);

    if (constructor is null)
      return deps.ToImmutable();

    foreach (IParameterSymbol param in constructor.Parameters)
    {
      string typeName = param.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      deps.Add(HandlerExtractor.CreateServiceBinding(param, typeName, compilation));
    }

    return deps.ToImmutable();
  }

  private static HandlerReturnType InferReturnTypeFromInterfaces(INamedTypeSymbol classSymbol)
  {
    foreach (INamedTypeSymbol iface in classSymbol.AllInterfaces)
    {
      if (!iface.IsGenericType || !IsMediatorInterface(iface))
        continue;

      if (iface.Name is not ("IQuery" or "ICommand" or "IIdempotentCommand"))
        continue;

      if (iface.TypeArguments.Length > 0)
      {
        ITypeSymbol resultType = iface.TypeArguments[0];
        string fullTypeName = resultType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string shortTypeName = resultType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        return HandlerReturnType.TaskOf(fullTypeName, shortTypeName, ResultValueKinds.Of(resultType));
      }
    }

    return HandlerReturnType.Task;
  }

  private static ImmutableArray<InterfaceImplementationDefinition> ExtractFilterInterfaces(INamedTypeSymbol classSymbol)
  {
    ImmutableArray<InterfaceImplementationDefinition>.Builder filterInterfaces =
      ImmutableArray.CreateBuilder<InterfaceImplementationDefinition>();

    foreach (INamedTypeSymbol iface in classSymbol.AllInterfaces)
    {
      if (IsMediatorInterface(iface))
        continue;

      if (IsCommonDotNetInterface(iface))
        continue;

      string fullTypeName = iface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      filterInterfaces.Add(new InterfaceImplementationDefinition(
        FullInterfaceTypeName: fullTypeName,
        Properties: []));
    }

    return filterInterfaces.ToImmutable();
  }

  private static bool IsCommonDotNetInterface(INamedTypeSymbol iface)
  {
    string? containingNamespace = iface.ContainingNamespace?.ToDisplayString();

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

    ImmutableArray<SegmentDefinition>.Builder merged = ImmutableArray.CreateBuilder<SegmentDefinition>();
    merged.AddRange(patternSegments);

    HashSet<string> existingNames = [];

    foreach (SegmentDefinition segment in patternSegments)
    {
      if (segment is ParameterDefinition param)
        existingNames.Add(param.Name.ToLowerInvariant());
      else if (segment is OptionDefinition option)
        existingNames.Add((option.LongForm ?? option.ShortForm ?? "").ToLowerInvariant());
    }

    foreach (SegmentDefinition segment in propertySegments)
    {
      string name = segment switch
      {
        ParameterDefinition param => param.Name.ToLowerInvariant(),
        OptionDefinition option => (option.LongForm ?? option.ShortForm ?? "").ToLowerInvariant(),
        _ => ""
      };

      if (!string.IsNullOrEmpty(name) && !existingNames.Contains(name))
        merged.Add(segment);
    }

    return merged.ToImmutable();
  }
}
