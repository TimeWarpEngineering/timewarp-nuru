#region Purpose
// Incremental source generator that wires locators, extractors, and emitters to produce the
// RunAsync interceptor.
#endregion
#region Design
// Pipeline:
//   1. Locate Build() call sites → each Build() is one unique app
//   2. For each Build(), extract AppModel with all entry points (RunAsync, RunReplAsync)
//   3. Locate [NuruRoute] and [Operation] classes → RouteDefinition, plus opt-in
//      referenced-assembly endpoints ([assembly: NuruEndpointAssembly], Map<T>())
//   4. Collect route locations for error reporting
//   5. Validate the combined model (fluent + endpoints)
//   6. Report diagnostics and emit generated interceptor code
// This generator also performs all model validation, so it runs on the exact model being emitted.
//
// Consumer surface: generated code compiles into the consumer's assembly, so an emitter may name
// only public types and members of the TimeWarp.Nuru* runtime assemblies (TimeWarp.Nuru,
// TimeWarp.Nuru.Daemon, TimeWarp.Nuru.McpHost) plus what the consumer itself declares or the
// TimeWarp.Nuru.Build task writes into it (TimeWarp.Nuru.Generated.NuruUserTypesJsonContext,
// NuruJsonMemberContext). Anything the generated code calls into the runtime must be public, even
// when it is plumbing; keep it in the runtime and expose a narrow public entry point rather than
// emitting an internal name. Repo tests cannot catch a breach: internals-visible-to.g.cs grants
// InternalsVisibleTo to every test assembly. generator-75-consumer-surface-no-ivt compiles every
// emitter's output under an ungranted assembly name, so a new emitter path that can name a
// runtime type adds a case there.
// - Endpoint provider order matters: DistinctBy in CreateGeneratorModelWithValidation keeps the first route
//   per type, so a type both discovered and mapped stays discoverable.
// - `Map<T>()` on a referenced-assembly endpoint type adds that endpoint to the mapping app only.
// - Output is split in two stages. Stage A reports diagnostics uncached because they carry Roslyn Locations.
//   Stage B emits from the equatable GeneratorModel plus a precomputed equatable EnumInfo set, so the heavy
//   emit caches.
// - Never feed the Compilation or Location-bearing diagnostics into Stage B; that would re-run
//   InterceptorEmitter.Emit on every edit. Enum resolution needs the Compilation but only produces the
//   equatable EnumInfo, so it caches when enum shapes are unchanged.
// - Full configuration sources are emitted when the syntax locator or modeled constructor dependencies indicate use.
// - The empty-string `Map("")` route keeps its location so NURU_R004 can point at it.
// - Null models are not filtered out of the Build() results; CreateGeneratorModelWithValidation handles them
//   so diagnostics from every result are collected.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

[Generator]
public sealed partial class NuruGenerator : IIncrementalGenerator
{
  private const string NuruRouteAttributeFullName = "TimeWarp.Nuru.NuruRouteAttribute";
  private const string OperationAttributeFullName = "TimeWarp.Contracts.OperationAttribute";

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<ExtractionResult> buildExtractionResultsIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => BuildLocator.IsPotentialMatch(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => AppExtractor.ExtractFromBuildCall(generatorSyntaxContext, cancellationToken));

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> routeEndpointsIncrementalValuesProvider = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        NuruRouteAttributeFullName,
        predicate: static (syntaxNode, _) => IsRouteTypeDeclaration(syntaxNode),
        transform: static (generatorAttributeSyntaxContext, cancellationToken) => ExtractEndpointWithLocation(generatorAttributeSyntaxContext, cancellationToken))
      .Where(static endpointWithLocationAndDiagnostics => endpointWithLocationAndDiagnostics is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> operationEndpointsIncrementalValuesProvider = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        OperationAttributeFullName,
        predicate: static (syntaxNode, _) => IsRouteTypeDeclaration(syntaxNode),
        transform: static (generatorAttributeSyntaxContext, cancellationToken) => HasNuruRouteAttribute(generatorAttributeSyntaxContext) ? null : ExtractEndpointWithLocation(generatorAttributeSyntaxContext, cancellationToken))
      .Where(static endpointWithLocationAndDiagnostics => endpointWithLocationAndDiagnostics is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> assemblyEndpointsIncrementalValuesProvider = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        ReferencedEndpointLocator.AssemblyAttributeMetadataName,
        predicate: static (syntaxNode, _) => syntaxNode is CompilationUnitSyntax,
        transform: static (generatorAttributeSyntaxContext, cancellationToken) => ExtractAssemblyEndpoints(generatorAttributeSyntaxContext, cancellationToken))
      .SelectMany(static (endpoints, _) => endpoints)
      .Where(static endpointWithLocationAndDiagnostics => endpointWithLocationAndDiagnostics is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> mappedReferencedEndpointsIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => ReferencedEndpointLocator.IsGenericMapCall(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => ExtractMappedReferencedEndpoint(generatorSyntaxContext, cancellationToken))
      .Where(static endpointWithLocationAndDiagnostics => endpointWithLocationAndDiagnostics is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> endpointsWithDiagnosticsIncrementalValuesProvider = routeEndpointsIncrementalValuesProvider
      .Collect()
      .Combine(operationEndpointsIncrementalValuesProvider.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .Combine(assemblyEndpointsIncrementalValuesProvider.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .Combine(mappedReferencedEndpointsIncrementalValuesProvider.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .SelectMany(static (endpoints, _) => endpoints);

    IncrementalValueProvider<ImmutableArray<RouteDefinition?>> collectedEndpointsIncrementalValueProvider =
      endpointsWithDiagnosticsIncrementalValuesProvider
        .Select(static (endpointWithLocationAndDiagnostics, _) => endpointWithLocationAndDiagnostics?.RouteDefinition)
        .Collect();

    IncrementalValueProvider<ImmutableArray<Diagnostic>> endpointDiagnosticsIncrementalValueProvider =
      endpointsWithDiagnosticsIncrementalValuesProvider
        .SelectMany(static (endpointWithLocationAndDiagnostics, _) => endpointWithLocationAndDiagnostics?.Diagnostics ?? [])
        .Collect();

    IncrementalValuesProvider<RouteWithLocation?> fluentRouteLocationsIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => IsMapInvocation(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => GetFluentRouteLocation(generatorSyntaxContext, cancellationToken))
      .Where(static routeWithLocation => routeWithLocation is not null);

    IncrementalValueProvider<ImmutableDictionary<string, Location>> routeLocationsIncrementalValueProvider =
      fluentRouteLocationsIncrementalValuesProvider
        .Collect()
        .Combine(endpointsWithDiagnosticsIncrementalValuesProvider.Collect())
        .Select(static (data, _) =>
        {
          ImmutableDictionary<string, Location>.Builder builder =
            ImmutableDictionary.CreateBuilder<string, Location>();

          foreach (RouteWithLocation? routeWithLocation in data.Left)
          {
            if (routeWithLocation is not null && !builder.ContainsKey(routeWithLocation.Pattern))
              builder[routeWithLocation.Pattern] = routeWithLocation.Location;
          }

          foreach (EndpointWithLocationAndDiagnostics? endpointWithLocationAndDiagnostics in data.Right)
          {
            if (endpointWithLocationAndDiagnostics?.Pattern is not null && !builder.ContainsKey(endpointWithLocationAndDiagnostics.Pattern))
              builder[endpointWithLocationAndDiagnostics.Pattern] = endpointWithLocationAndDiagnostics.Location;
          }

          return builder.ToImmutable();
        });

    IncrementalValueProvider<AssemblyMetadata> assemblyMetadataIncrementalValueProvider = context.CompilationProvider
      .Select(static (compilation, _) => AssemblyMetadataExtractor.Extract(compilation));

    IncrementalValueProvider<string?> generatedMediatorNamespaceIncrementalValueProvider = context.CompilationProvider
      .Combine(context.AnalyzerConfigOptionsProvider)
      .Select(static (data, _) => GeneratedMediatorDetector.Detect(data.Left, data.Right));

    IncrementalValueProvider<bool> hasConfigurationIncrementalValueProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => AddConfigurationLocator.IsPotentialMatch(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => AddConfigurationLocator.UsesConfiguration(generatorSyntaxContext, cancellationToken))
      .Where(static usesConfiguration => usesConfiguration)
      .Collect()
      .Select(static (matches, _) => matches.Length > 0);

    IncrementalValueProvider<GeneratorModelWithDiagnostics?> generatorModelWithDiagnosticsIncrementalValueProvider = buildExtractionResultsIncrementalValuesProvider
      .Collect()
      .Combine(collectedEndpointsIncrementalValueProvider)
      .Combine(routeLocationsIncrementalValueProvider)
      .Combine(endpointDiagnosticsIncrementalValueProvider)
      .Combine(assemblyMetadataIncrementalValueProvider)
      .Combine(generatedMediatorNamespaceIncrementalValueProvider)
      .Combine(hasConfigurationIncrementalValueProvider)
      .Combine(context.CompilationProvider.Combine(context.AnalyzerConfigOptionsProvider))
      .Select(static (data, cancellationToken) => CreateGeneratorModelWithValidation(
        data.Left.Left.Left.Left.Left.Left.Left,
        data.Left.Left.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Right,
        data.Left.Left.Right,
        data.Left.Right,
        data.Right.Left,
        data.Right.Right.GlobalOptions.TryGetValue("build_property.DesignTimeBuild", out string? designTimeBuild) &&
          string.Equals(designTimeBuild, "true", StringComparison.OrdinalIgnoreCase),
        cancellationToken));

    IncrementalValueProvider<GeneratorModel?> modelIncrementalValueProvider =
      generatorModelWithDiagnosticsIncrementalValueProvider
        .Select(static (generatorModelWithDiagnostics, _) => generatorModelWithDiagnostics?.GeneratorModel)
        .WithTrackingName("NuruGeneratorModel");

    IncrementalValueProvider<EquatableArray<EnumInfo>> enumInfoIncrementalValueProvider =
      modelIncrementalValueProvider
        .Combine(context.CompilationProvider)
        .Select(static (data, cancellationToken) => EnumInfoExtractor.Resolve(data.Left, data.Right, cancellationToken))
        .WithTrackingName("NuruEnumInfo");

    context.RegisterSourceOutput(
      generatorModelWithDiagnosticsIncrementalValueProvider,
      static (sourceProductionContext, generatorModelWithDiagnostics) =>
      {
        if (generatorModelWithDiagnostics is null)
          return;

        foreach (Diagnostic diagnostic in generatorModelWithDiagnostics.Diagnostics)
        {
          sourceProductionContext.ReportDiagnostic(diagnostic);
        }

        if (generatorModelWithDiagnostics.GeneratorModel is null)
          return;

        ReportLoggerWithoutConfigurationWarnings(sourceProductionContext, generatorModelWithDiagnostics.GeneratorModel);
      });

    IncrementalValueProvider<ImmutableArray<RunAsyncCall>> runAsyncCallsIncrementalValueProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => RunAsyncLocator.IsPotentialMatch(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => RunAsyncLocator.LocateCall(generatorSyntaxContext, cancellationToken))
      .Where(static runAsyncCall => runAsyncCall is not null)
      .Select(static (runAsyncCall, _) => runAsyncCall!)
      .Collect();

    context.RegisterSourceOutput(
      runAsyncCallsIncrementalValueProvider.Combine(generatorModelWithDiagnosticsIncrementalValueProvider),
      static (sourceProductionContext, data) => ReportRunAsyncDiagnostics(sourceProductionContext, data.Left, data.Right));

    context.RegisterSourceOutput(
      modelIncrementalValueProvider.Combine(enumInfoIncrementalValueProvider),
      static (sourceProductionContext, data) =>
      {
        (GeneratorModel? generatorModel, EquatableArray<EnumInfo> enumInfoEquatableArray) = data;

        if (generatorModel is null)
          return;

        string source = InterceptorEmitter.Emit(generatorModel, enumInfoEquatableArray);
        sourceProductionContext.AddSource("NuruGenerated.g.cs", source);
      });
  }

  private static bool IsMapInvocation(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    return memberAccessExpressionSyntax.Name.Identifier.Text == "Map";
  }

  private static RouteWithLocation? GetFluentRouteLocation(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    _ = cancellationToken;

    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ArgumentSyntax firstArgumentSyntax = argumentListSyntax.Arguments[0];
    ExpressionSyntax? expressionSyntax = firstArgumentSyntax.Expression;

    if (expressionSyntax is not LiteralExpressionSyntax literalExpressionSyntax ||
        !literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression))
    {
      return null;
    }

    string? pattern = literalExpressionSyntax.Token.ValueText;
    if (pattern is null)
      return null;

    Location location = literalExpressionSyntax.GetLocation();

    return new RouteWithLocation(pattern, location, RouteDefinition: null);
  }
}
