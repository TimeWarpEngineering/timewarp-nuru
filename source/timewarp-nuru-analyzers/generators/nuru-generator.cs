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
// - Full configuration sources are emitted only when AddConfigurationLocator finds configuration use in the
//   compilation.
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
    IncrementalValuesProvider<ExtractionResult> buildExtractionResults = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (node, _) => BuildLocator.IsPotentialMatch(node),
        transform: static (ctx, ct) => AppExtractor.ExtractFromBuildCall(ctx, ct));

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> routeEndpoints = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        NuruRouteAttributeFullName,
        predicate: static (node, _) => IsRouteTypeDeclaration(node),
        transform: static (ctx, ct) => ExtractEndpointWithLocation(ctx, ct))
      .Where(static result => result is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> operationEndpoints = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        OperationAttributeFullName,
        predicate: static (node, _) => IsRouteTypeDeclaration(node),
        transform: static (ctx, ct) => HasNuruRouteAttribute(ctx) ? null : ExtractEndpointWithLocation(ctx, ct))
      .Where(static result => result is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> assemblyEndpoints = context.SyntaxProvider
      .ForAttributeWithMetadataName(
        ReferencedEndpointLocator.AssemblyAttributeMetadataName,
        predicate: static (node, _) => node is CompilationUnitSyntax,
        transform: static (ctx, ct) => ExtractAssemblyEndpoints(ctx, ct))
      .SelectMany(static (endpoints, _) => endpoints)
      .Where(static result => result is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> mappedReferencedEndpoints = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (node, _) => ReferencedEndpointLocator.IsGenericMapCall(node),
        transform: static (ctx, ct) => ExtractMappedReferencedEndpoint(ctx, ct))
      .Where(static result => result is not null);

    IncrementalValuesProvider<EndpointWithLocationAndDiagnostics?> endpointsWithDiagnostics = routeEndpoints
      .Collect()
      .Combine(operationEndpoints.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .Combine(assemblyEndpoints.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .Combine(mappedReferencedEndpoints.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .SelectMany(static (endpoints, _) => endpoints);

    IncrementalValueProvider<ImmutableArray<RouteDefinition?>> collectedEndpoints =
      endpointsWithDiagnostics
        .Select(static (r, _) => r?.Route)
        .Collect();

    IncrementalValueProvider<ImmutableArray<Diagnostic>> endpointDiagnostics =
      endpointsWithDiagnostics
        .SelectMany(static (r, _) => r?.Diagnostics ?? [])
        .Collect();

    IncrementalValuesProvider<RouteWithLocation?> fluentRouteLocations = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (node, _) => IsMapInvocation(node),
        transform: static (ctx, ct) => GetFluentRouteLocation(ctx, ct))
      .Where(static info => info is not null);

    IncrementalValueProvider<ImmutableDictionary<string, Location>> routeLocations =
      fluentRouteLocations
        .Collect()
        .Combine(endpointsWithDiagnostics.Collect())
        .Select(static (data, _) =>
        {
          ImmutableDictionary<string, Location>.Builder builder =
            ImmutableDictionary.CreateBuilder<string, Location>();

          foreach (RouteWithLocation? route in data.Left)
          {
            if (route is not null && !builder.ContainsKey(route.Pattern))
              builder[route.Pattern] = route.Location;
          }

          foreach (EndpointWithLocationAndDiagnostics? endpoint in data.Right)
          {
            if (endpoint?.Pattern is not null && !builder.ContainsKey(endpoint.Pattern))
              builder[endpoint.Pattern] = endpoint.Location;
          }

          return builder.ToImmutable();
        });

    IncrementalValueProvider<AssemblyMetadata> assemblyMetadata = context.CompilationProvider
      .Select(static (compilation, _) => AssemblyMetadataExtractor.Extract(compilation));

    IncrementalValueProvider<string?> generatedMediatorNamespace = context.CompilationProvider
      .Combine(context.AnalyzerConfigOptionsProvider)
      .Select(static (data, _) => GeneratedMediatorDetector.Detect(data.Left, data.Right));

    IncrementalValueProvider<bool> hasConfiguration = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (node, _) => AddConfigurationLocator.IsPotentialMatch(node),
        transform: static (ctx, ct) => AddConfigurationLocator.UsesConfiguration(ctx, ct))
      .Where(static usesConfiguration => usesConfiguration)
      .Collect()
      .Select(static (matches, _) => matches.Length > 0);

    IncrementalValueProvider<GeneratorModelWithDiagnostics?> generatorModelWithDiagnostics = buildExtractionResults
      .Collect()
      .Combine(collectedEndpoints)
      .Combine(routeLocations)
      .Combine(endpointDiagnostics)
      .Combine(assemblyMetadata)
      .Combine(generatedMediatorNamespace)
      .Combine(hasConfiguration)
      .Combine(context.CompilationProvider)
      .Select(static (data, ct) => CreateGeneratorModelWithValidation(
        data.Left.Left.Left.Left.Left.Left.Left,
        data.Left.Left.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Left.Right,
        data.Left.Left.Left.Right,
        data.Left.Left.Right,
        data.Left.Right,
        data.Right,
        ct));

    IncrementalValueProvider<GeneratorModel?> modelProvider =
      generatorModelWithDiagnostics
        .Select(static (modelWithDiags, _) => modelWithDiags?.Model)
        .WithTrackingName("NuruGeneratorModel");

    IncrementalValueProvider<EquatableArray<EnumInfo>> enumInfoProvider =
      modelProvider
        .Combine(context.CompilationProvider)
        .Select(static (data, ct) => EnumInfoExtractor.Resolve(data.Left, data.Right, ct))
        .WithTrackingName("NuruEnumInfo");

    context.RegisterSourceOutput(
      generatorModelWithDiagnostics,
      static (ctx, modelWithDiags) =>
      {
        if (modelWithDiags is null)
          return;

        foreach (Diagnostic diagnostic in modelWithDiags.Diagnostics)
        {
          ctx.ReportDiagnostic(diagnostic);
        }

        if (modelWithDiags.Model is null)
          return;

        ReportLoggerWithoutConfigurationWarnings(ctx, modelWithDiags.Model);
      });

    IncrementalValueProvider<ImmutableArray<RunAsyncCall>> runAsyncCalls = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (node, _) => RunAsyncLocator.IsPotentialMatch(node),
        transform: static (ctx, ct) => RunAsyncLocator.LocateCall(ctx, ct))
      .Where(static call => call is not null)
      .Select(static (call, _) => call!)
      .Collect();

    context.RegisterSourceOutput(
      runAsyncCalls.Combine(generatorModelWithDiagnostics),
      static (ctx, data) => ReportRunAsyncNotIntercepted(ctx, data.Left, data.Right));

    context.RegisterSourceOutput(
      modelProvider.Combine(enumInfoProvider),
      static (ctx, data) =>
      {
        (GeneratorModel? model, EquatableArray<EnumInfo> enumInfo) = data;

        if (model is null)
          return;

        string source = InterceptorEmitter.Emit(model, enumInfo);
        ctx.AddSource("NuruGenerated.g.cs", source);
      });
  }

  private static bool IsMapInvocation(RoslynSyntaxNode node)
  {
    if (node is not InvocationExpressionSyntax invocation)
      return false;

    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
      return false;

    return memberAccess.Name.Identifier.Text == "Map";
  }

  private static RouteWithLocation? GetFluentRouteLocation(GeneratorSyntaxContext context, CancellationToken cancellationToken)
  {
    _ = cancellationToken;

    if (context.Node is not InvocationExpressionSyntax invocation)
      return null;

    ArgumentListSyntax? argumentList = invocation.ArgumentList;
    if (argumentList is null || argumentList.Arguments.Count == 0)
      return null;

    ArgumentSyntax firstArgument = argumentList.Arguments[0];
    ExpressionSyntax? expression = firstArgument.Expression;

    if (expression is not LiteralExpressionSyntax literal ||
        !literal.IsKind(SyntaxKind.StringLiteralExpression))
    {
      return null;
    }

    string? pattern = literal.Token.ValueText;
    if (pattern is null)
      return null;

    Location location = literal.GetLocation();

    return new RouteWithLocation(pattern, location, Route: null);
  }
}
