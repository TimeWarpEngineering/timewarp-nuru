#region Purpose
// Extracts route definitions from [NuruRoute] endpoint classes: pattern, group prefix, message type,
// [Parameter]/[Option] properties, and the nested Handler class.
#endregion

#region Design
// ENDPOINT SCOPING: All [NuruRoute] classes in a compilation are collected globally by the
// source generator. They are filtered per-app via FilterEndpointsForApp() during emission.
// .DiscoverEndpoints() includes ALL endpoints; .Map<T>() includes only that type.
// Extraction runs on the type symbol, so a referenced-assembly type (ReferencedEndpointLocator)
// goes through the same code. A diagnostic whose attribute syntax is not in this compilation
// (metadata, or an IDE project reference) uses the opt-in site.
//
// ALIAS GENERATION: ExtractAndCombineAliases builds full alias strings that completely replace
// groupPrefix + pattern. For group aliases, the alias replaces one GROUP's entire prefix (which
// may be multi-word, e.g. "git remote") by index into GroupInfo.GroupPrefixes. The emitter should
// NOT re-match literal segments after the alias prefix.
//
// DEFAULT LITERALS: A finite constant is formatted with the suffix its type needs (1.5m, 2.0f).
// NaN and the infinities use the named constants. An enum member stays a member name.
// A const field whose type is an enum stays a symbol. A flags combination or a cast
// becomes a cast to the enum type. A field or property symbol is fully qualified.
// Object creation, an invocation, or a method group becomes default!.
// = null! on a non-nullable reference is copied as null!.
// A positional record property takes its primary-constructor parameter default.
// An initializer that is only a parameter (= Name) takes that parameter default.
// Any other initializer that reads a parameter has no default.
// Capabilities omit default!, null!, and a non-const field or property. They show a
// plain number, the enum member name, or the member names of a [Flags] combination.
// The object initializer omits default! when the caller supplies no value, so the
// declared initializer runs. A type with no parameterless constructor is new(args)
// for the constructor whose parameters match property names.
// A property with no syntax in this compilation (a referenced assembly) has an unknown
// initializer: default!, so the compiled initializer runs, with [DefaultValue] as the capabilities
// display only. A positional record parameter default is in metadata and is copied.
//
// TOOL HINTS: Destructive and OpenWorld are TimeWarp.Contracts attributes, matched by metadata
// name, on every endpoint class. Absence is unset. No argument, or any argument other than false,
// is true. TimeWarp.Nuru does not define those attributes, so one short name exists.
// An operation's title is OperationAttribute.Title. Blank or whitespace is no title, and
// [DisplayName] is not a title source for an operation. A [NuruRoute] class with no [Operation]
// reads [DisplayName], because it has no operation attribute to carry a title.
// OPERATIONS: An [Operation] without a mediator kind is not an endpoint ([NuruRoute] still is). That check
// runs before
// pattern validation so a non-endpoint operation reports no route-pattern diagnostic. A non-blank
// [Operation(Group)]
// is metadata only and replaces any route-group prefix.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static partial class EndpointExtractor
{
  private const string NuruRouteAttributeName = "NuruRoute";
  private const string NuruRouteAliasAttributeName = "NuruRouteAlias";
  private const string NuruRouteExampleAttributeName = "NuruRouteExample";
  private const string DestructiveAttributeFullName = "TimeWarp.Contracts.DestructiveAttribute";
  private const string LocalOnlyAttributeFullName = "TimeWarp.Nuru.LocalOnlyAttribute";
  private const string ExclusiveAttributeFullName = "TimeWarp.Nuru.ExclusiveAttribute";
  private const string OpenWorldAttributeFullName = "TimeWarp.Contracts.OpenWorldAttribute";
  private const string DisplayNameAttributeFullName = "System.ComponentModel.DisplayNameAttribute";
  private const string DefaultValueAttributeFullName = "System.ComponentModel.DefaultValueAttribute";
  private const string ParameterAttributeName = "Parameter";
  private const string OptionAttributeName = "Option";
  private const string GroupOptionAttributeName = "GroupOption";

  private static readonly SymbolDisplayFormat FullyQualifiedMemberSymbolDisplayFormat = new(
    globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    memberOptions: SymbolDisplayMemberOptions.IncludeContainingType);

  internal const string UnemittableDefaultLiteral = "default!";

  internal const string NullForgivingDefaultLiteral = "null!";

  private readonly record struct PropertyDefault(string? Code, string? Display);

  public static EndpointExtractionResult Extract
  (
    TypeDeclarationSyntax classTypeDeclarationSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    INamedTypeSymbol? classNamedTypeSymbol = semanticModel.GetDeclaredSymbol(classTypeDeclarationSyntax, cancellationToken);
    if (classNamedTypeSymbol is null)
      return EndpointExtractionResult.EmptyEndpointExtractionResult;

    return Extract(classNamedTypeSymbol, semanticModel.Compilation, classTypeDeclarationSyntax.Identifier.GetLocation(), cancellationToken);
  }

  public static EndpointExtractionResult Extract
  (
    INamedTypeSymbol classNamedTypeSymbol,
    Compilation compilation,
    Location fallbackLocation,
    CancellationToken cancellationToken
  )
  {
    RouteIdentity routeIdentity = ResolveRouteIdentity(classNamedTypeSymbol, compilation, fallbackLocation);
    if (!routeIdentity.HasNuruRoute && !routeIdentity.HasOperation)
      return EndpointExtractionResult.EmptyEndpointExtractionResult;

    string? pattern = routeIdentity.Pattern;
    string? description = routeIdentity.Description;
    Location attributeLocation = routeIdentity.Location;
    if (pattern is null)
      return EndpointExtractionResult.EmptyEndpointExtractionResult;

    string messageType = InferMessageType(classNamedTypeSymbol);
    if (!routeIdentity.HasNuruRoute && messageType == "Unspecified")
      return EndpointExtractionResult.EmptyEndpointExtractionResult;

    Diagnostic? patternDiagnostic = ValidateRoutePattern(pattern, attributeLocation);
    if (patternDiagnostic is not null)
    {
      return EndpointExtractionResult.Failure(patternDiagnostic);
    }

    EquatableArray<string> operationGroupPathEquatableArray = SplitOperationGroup(routeIdentity.OperationGroup);
    GroupInfo groupInfo = ExtractGroupInfo(classNamedTypeSymbol);
    groupInfo = operationGroupPathEquatableArray.IsDefaultOrEmpty
      ? ApplyCliBindingGroup(groupInfo, classNamedTypeSymbol)
      : WithoutRoutePrefix(groupInfo);

    if (!TrySelectConstructorArguments(
      classNamedTypeSymbol,
      compilation,
      attributeLocation,
      routeIdentity.HasOperation,
      out EquatableArray<string> constructorArgumentsEquatableArray,
      out Diagnostic? constructorDiagnostic))
    {
      return EndpointExtractionResult.Failure(constructorDiagnostic!);
    }

    ImmutableArray<Diagnostic>.Builder endpointDiagnosticsBuilder = ImmutableArray.CreateBuilder<Diagnostic>();
    ImmutableArray<SegmentDefinition> segments = ExtractSegmentsFromProperties(
      classNamedTypeSymbol,
      compilation,
      endpointDiagnosticsBuilder,
      routeIdentity.HasOperation,
      cancellationToken);

    ImmutableArray<SegmentDefinition> patternSegments = string.IsNullOrEmpty(pattern)
      ? []
      : [new LiteralDefinition(0, pattern)];

    ImmutableArray<SegmentDefinition> mergedSegments = MergeSegments(patternSegments, segments);

    HandlerDefinition? handlerDefinition = ExtractHandler(
      classNamedTypeSymbol,
      compilation,
      cancellationToken,
      routeIdentity.HasOperation,
      constructorArgumentsEquatableArray);
    Diagnostic? missingHandlerDiagnostic = null;
    if (handlerDefinition is null)
    {
      bool visible = HasVisibleHandler(compilation, classNamedTypeSymbol);
      if (!routeIdentity.HasOperation && !visible)
        return EndpointExtractionResult.EmptyEndpointExtractionResult;

      handlerDefinition = CreateMediatorHandler(
        classNamedTypeSymbol,
        messageType,
        handlerVisible: visible,
        compilation,
        cancellationToken,
        constructorArgumentsEquatableArray);

      if (routeIdentity.HasOperation && !visible)
      {
        missingHandlerDiagnostic = Diagnostic.Create(
          DiagnosticDescriptors.MissingHandlerDiagnosticDescriptor,
          attributeLocation,
          classNamedTypeSymbol.Name);
      }
    }

    ImmutableArray<InterfaceImplementationDefinition> filterInterfaces = ExtractFilterInterfaces(classNamedTypeSymbol);

    int specificity = mergedSegments.Sum(segmentDefinition => segmentDefinition.SpecificityContribution);

    ImmutableArray<string> aliases = ExtractAndCombineAliases(classNamedTypeSymbol, groupInfo, pattern);

    ImmutableArray<ExampleDefinition> examples = ExtractNuruRouteExampleAttributes(classNamedTypeSymbol);

    RouteDefinition routeDefinition = RouteDefinition.Create(
      originalPattern: pattern,
      segmentsEquatableArray: mergedSegments,
      handlerDefinition: handlerDefinition,
      messageType: messageType,
      description: description,
      details: routeIdentity.Details,
      groupPrefix: groupInfo.FullPrefix,
      groupTypeHierarchyEquatableArray: groupInfo.TypeHierarchy,
      computedSpecificity: specificity,
      aliasesEquatableArray: aliases,
      implementsEquatableArray: filterInterfaces,
      examplesEquatableArray: examples,
      destructive: BoolAttributeValue(classNamedTypeSymbol, DestructiveAttributeFullName),
      isLocalOnly: HasAttribute(classNamedTypeSymbol, LocalOnlyAttributeFullName),
      groupPathEquatableArray: operationGroupPathEquatableArray,
      isExclusive: HasAttribute(classNamedTypeSymbol, ExclusiveAttributeFullName),
      openWorld: BoolAttributeValue(classNamedTypeSymbol, OpenWorldAttributeFullName),
      title: TitleValue(classNamedTypeSymbol, routeIdentity.HasOperation),
      groupDescriptionsEquatableArray: groupInfo.GroupDescriptions);

    if (missingHandlerDiagnostic is not null)
      endpointDiagnosticsBuilder.Add(missingHandlerDiagnostic);

    if (endpointDiagnosticsBuilder.Count > 0)
      return EndpointExtractionResult.SuccessWithDiagnostics(routeDefinition, endpointDiagnosticsBuilder.ToImmutable());

    return EndpointExtractionResult.Success(routeDefinition);
  }

  private const string MediatorNamespace = "TimeWarp.Mediator";
}
