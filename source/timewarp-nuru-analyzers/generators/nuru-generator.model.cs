#region Purpose
// Generator model creation, validation, endpoint filtering and intercept site merging
// (NuruGenerator partial).
#endregion

#region Design
// Design-time builds can have a stale context or none until the first real build.
// - Constructors in referenced assemblies have no syntax in the consuming compilation.
// - Apps are deduplicated by BuildLocation, the source location of the Build() call, which uniquely
//   identifies an app.
// - An app with no entry-point call is still emitted when its Build() can be intercepted, so an in- process
//   host can read NuruApp.Capabilities without calling RunAsync().
// - NURU_A003 fires only when apps are built in more than one source file.
// - Keep diagnostics for failed apps but exclude them from emission because transient constructor expansion
//   recurses indefinitely on a dependency cycle.
// - Each app validates its own fluent routes combined with its filtered endpoints, which catches duplicates
//   between fluent and endpoint definitions.
// - Endpoint filtering priority is FilterGroupTypeNames (DiscoverEndpoints(typeof(...))) first, then explicit
//   Map<T>() calls, then unfiltered DiscoverEndpoints(); with none of these an app gets no endpoints, for
//   test isolation.
// - The FilterGroupTypeNames check must run before the DiscoverEndpoints check because both set
//   DiscoverEndpoints=true.
// - A referenced endpoint found only through Map<T>() belongs to the app that maps it.
// - A CLI binding can supply a route prefix independently of the base types.
// - Each base type owns its whole prefix (possibly empty or multi-word). The first matching type
//   in root-to-leaf order keeps its prefix and descendants. For a root group (index 0)
//   it also strips the root prefix, which allows subset editions of a root group.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class NuruGenerator : IIncrementalGenerator
{
  private static GeneratorModelWithDiagnostics? CreateGeneratorModelWithValidation
  (
    ImmutableArray<ExtractionResult> extractionResults,
    ImmutableArray<RouteDefinition?> endpoints,
    ImmutableDictionary<string, Location> routeLocations,
    ImmutableArray<Diagnostic> endpointDiagnostics,
    AssemblyMetadata assemblyMetadata,
    string? generatedMediatorNamespace,
    bool hasConfiguration,
    Compilation compilation,
    bool isDesignTimeBuild,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    bool hasGeneratedMediator = generatedMediatorNamespace is not null;

    List<Diagnostic> allDiagnostics = [];

    foreach (ExtractionResult extractionResult in extractionResults)
    {
      allDiagnostics.AddRange(extractionResult.Diagnostics);
    }

    allDiagnostics.AddRange(endpointDiagnostics);

    Dictionary<string, AppModel> uniqueApps = [];
    HashSet<string> appsWithErrors = [with(StringComparer.Ordinal)];

    foreach (ExtractionResult resultExtractionResult in extractionResults)
    {
      if (resultExtractionResult.AppModel is null || (resultExtractionResult.AppModel.InterceptSitesByMethodEquatableArray.Length == 0 && resultExtractionResult.AppModel.BuildInterceptSite is null))
        continue;

      string key = resultExtractionResult.AppModel.BuildLocation ?? "unknown";

      if (resultExtractionResult.HasErrors)
        appsWithErrors.Add(key);

      if (!uniqueApps.TryGetValue(key, out AppModel? existingAppModel))
      {
        AppModel enrichedAppModel = resultExtractionResult.AppModel with
        {
          HasHelp = true,
          HasConfiguration = resultExtractionResult.AppModel.HasConfiguration || hasConfiguration
        };
        uniqueApps[key] = enrichedAppModel;
      }
      else
      {
        EquatableArray<InterceptSiteGroup> mergedSitesEquatableArray =
          MergeInterceptSites(existingAppModel.InterceptSitesByMethodEquatableArray, resultExtractionResult.AppModel.InterceptSitesByMethodEquatableArray);
        uniqueApps[key] = existingAppModel with { InterceptSitesByMethodEquatableArray = mergedSitesEquatableArray };
      }
    }

    if (uniqueApps.Count == 0)
      return new GeneratorModelWithDiagnostics(null, [.. allDiagnostics], [], false);

    ImmutableArray<RouteDefinition> allEndpoints = ModelValidator.ValidatePatterns(endpoints
      .OfType<RouteDefinition>()
      .DistinctBy(routeDefinition => routeDefinition.HandlerDefinition.FullTypeName ?? routeDefinition.EffectivePattern),
      routeLocations, allDiagnostics);

    int appFileCount = DiscoverEndpointsValidator.CountAppFiles(uniqueApps.Values);

    HashSet<string>? registeredResults = isDesignTimeBuild ? null : GetRegisteredJsonResults(compilation);
    ImmutableHashSet<(string MethodName, InterceptSiteModel Site)>.Builder tracedRunAsyncSitesBuilder = ImmutableHashSet.CreateBuilder<(string, InterceptSiteModel)>();
    bool hasLoggingConfigured = false;
    List<AppModel> apps = [];
    foreach ((string key, AppModel extractedAppModel) in uniqueApps)
    {
      int diagnosticStart = allDiagnostics.Count;
      AppModel appModel = extractedAppModel with
      {
        RoutesEquatableArray = ModelValidator.ValidatePatterns(extractedAppModel.RoutesEquatableArray, routeLocations, allDiagnostics)
      };

      foreach (InterceptSiteGroup interceptSiteGroup in appModel.InterceptSitesByMethodEquatableArray)
      {
        if (interceptSiteGroup.MethodName is "RunAsync" or "RunReplAsync")
        {
          foreach (InterceptSiteModel interceptSiteModel in interceptSiteGroup.SitesEquatableArray)
            tracedRunAsyncSitesBuilder.Add((interceptSiteGroup.MethodName, interceptSiteModel));
        }
      }

      hasLoggingConfigured |= appModel.HasLogging || (appModel.HasTelemetry && (appModel.OptionsTelemetryModel?.EnableLogging ?? true));

      ImmutableArray<RouteDefinition> endpointsForApp = FilterEndpointsForApp(appModel, allEndpoints);

      allDiagnostics.AddRange(
        DiscoverEndpointsValidator.Validate(appModel, endpointsForApp.Length, appFileCount, compilation));

      ImmutableArray<RouteDefinition> combinedRoutes = [.. appModel.RoutesEquatableArray.Concat(endpointsForApp)];

      foreach (RouteDefinition routeDefinition in combinedRoutes)
      {
        if (registeredResults is not null &&
            HandlerInvokerEmitter.GetJsonResultType(routeDefinition.HandlerDefinition) is string resultType &&
            !registeredResults.Contains(resultType))
        {
          allDiagnostics.Add(Diagnostic.Create(
            DiagnosticDescriptors.MissingJsonRegistrationDiagnosticDescriptor,
            RouteLocationLookup.FindOrNone(routeDefinition, routeLocations),
            routeDefinition.EffectivePattern, resultType));
        }
      }

      ImmutableArray<Diagnostic> validationDiagnostics = ModelValidator.Validate(
        appModel with { RoutesEquatableArray = combinedRoutes },
        routeLocations,
        appModel.ExtensionMethodsEquatableArray,
        hasGeneratedMediator,
        compilation);

      allDiagnostics.AddRange(validationDiagnostics);

      if (appsWithErrors.Contains(key) ||
          allDiagnostics.FindIndex(diagnosticStart, static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error) >= 0)
      {
        continue;
      }

      apps.Add(appModel with
      {
        RoutesEquatableArray = combinedRoutes,
        HasConfiguration = appModel.HasConfiguration || ConstructorsUseConfiguration(appModel, combinedRoutes)
      });
    }

    if (apps.Count == 0)
      return new GeneratorModelWithDiagnostics(null, [.. allDiagnostics], tracedRunAsyncSitesBuilder.ToImmutable(), hasLoggingConfigured);

    ImmutableArray<string> userUsings = [.. apps
      .SelectMany(eachAppModel => eachAppModel.UserUsingsEquatableArray)
      .Distinct()];

    GeneratorModel generatorModel = new(
      AppsEquatableArray: [.. apps],
      UserUsingsEquatableArray: userUsings,
      Version: assemblyMetadata.Version,
      CommitHash: assemblyMetadata.CommitHash,
      CommitDate: assemblyMetadata.CommitDate,
      GeneratedMediatorNamespace: generatedMediatorNamespace,
      ProblemRendererTypeName: EndpointExtractor.FindProblemRenderer(compilation));

    return new GeneratorModelWithDiagnostics(generatorModel, [.. allDiagnostics], tracedRunAsyncSitesBuilder.ToImmutable(), hasLoggingConfigured);
  }

  private static HashSet<string> GetRegisteredJsonResults(Compilation compilation)
  {
    HashSet<string> registeredResults = [with(StringComparer.Ordinal)];
    INamedTypeSymbol? contextNamedTypeSymbol = compilation.Assembly.GetTypeByMetadataName("TimeWarp.Nuru.Generated.NuruUserTypesJsonContext");
    if (contextNamedTypeSymbol is null)
      return registeredResults;

    foreach (AttributeData attributeData in contextNamedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() == "System.Text.Json.Serialization.JsonSerializableAttribute" &&
          attributeData.ConstructorArguments is [{ Value: ITypeSymbol typeSymbol }])
      {
        registeredResults.Add(typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        registeredResults.Add(typeSymbol.ToDisplayString());
      }
    }

    return registeredResults;
  }

  private static bool ConstructorsUseConfiguration(AppModel appModel, ImmutableArray<RouteDefinition> routes)
  {
    static bool IsConfiguration(string typeName) =>
      ServiceResolverEmitter.IsConfigurationType(typeName) || ServiceResolverEmitter.TryGetOptionsInnerType(typeName, out _);

    return appModel.ServicesEquatableArray.Any(serviceDefinition =>
        serviceDefinition.ConstructorParametersEquatableArray.Any(constructorParameter => IsConfiguration(constructorParameter.TypeName))) ||
      routes.Any(routeDefinition => routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray.Any(
        parameterBinding => IsConfiguration(parameterBinding.ParameterTypeName))) ||
      appModel.BehaviorsEquatableArray.Any(behaviorDefinition => behaviorDefinition.ConstructorDependenciesEquatableArray.Any(
        parameterBinding => IsConfiguration(parameterBinding.ParameterTypeName)));
  }

  private static ImmutableArray<RouteDefinition> FilterEndpointsForApp
  (
    AppModel appModel,
    ImmutableArray<RouteDefinition> allEndpoints
  )
  {
    if (!appModel.FilterGroupTypeNamesEquatableArray.IsDefaultOrEmpty)
    {
      HashSet<string> filters = new(appModel.FilterGroupTypeNamesEquatableArray, StringComparer.OrdinalIgnoreCase);
      ImmutableArray<RouteDefinition>.Builder selectedBuilder = ImmutableArray.CreateBuilder<RouteDefinition>();
      foreach (RouteDefinition endpointRouteDefinition in allEndpoints)
      {
        if (endpointRouteDefinition.IsExplicitOnly)
          continue;

        for (int i = 0; i < endpointRouteDefinition.GroupTypeHierarchyEquatableArray.Length; i++)
        {
          if (!filters.Contains(endpointRouteDefinition.GroupTypeHierarchyEquatableArray[i].TypeName))
            continue;

          if (!endpointRouteDefinition.GroupTypeHierarchyEquatableArray.Any(group => group.Prefix.Length > 0))
          {
            selectedBuilder.Add(endpointRouteDefinition);
            break;
          }

          string prefix = string.Join(" ", endpointRouteDefinition.GroupTypeHierarchyEquatableArray
            .Skip(Math.Max(1, i))
            .Select(group => group.Prefix)
            .Where(prefix => prefix.Length > 0));
          selectedBuilder.Add(endpointRouteDefinition.WithStrippedGroupPrefix(prefix.Length == 0 ? null : prefix));
          break;
        }
      }

      return selectedBuilder.ToImmutable();
    }

    if (!appModel.ExplicitEndpointTypesEquatableArray.IsDefaultOrEmpty && appModel.ExplicitEndpointTypesEquatableArray.Length > 0)
    {
      return
      [
        .. allEndpoints.Where
        (
          routeDefinition => appModel.ExplicitEndpointTypesEquatableArray.Any
          (
            t => routeDefinition.HandlerDefinition.FullTypeName?.EndsWith(t, StringComparison.Ordinal) == true ||
                 routeDefinition.HandlerDefinition.FullTypeName == t
          )
        )
      ];
    }

    if (appModel.DiscoverEndpoints)
      return [.. allEndpoints.Where(static routeDefinition => !routeDefinition.IsExplicitOnly)];

    return [];
  }

  private static EquatableArray<InterceptSiteGroup> MergeInterceptSites(
    EquatableArray<InterceptSiteGroup> aEquatableArray,
    EquatableArray<InterceptSiteGroup> bEquatableArray)
  {
    Dictionary<string, EquatableArray<InterceptSiteModel>> merged = [];
    foreach (InterceptSiteGroup interceptSiteGroup in aEquatableArray)
      merged[interceptSiteGroup.MethodName] = interceptSiteGroup.SitesEquatableArray;

    foreach (InterceptSiteGroup groupInterceptSiteGroup in bEquatableArray)
    {
      merged[groupInterceptSiteGroup.MethodName] = merged.TryGetValue(groupInterceptSiteGroup.MethodName, out EquatableArray<InterceptSiteModel> existingEquatableArray)
        ? existingEquatableArray.AddRange(groupInterceptSiteGroup.SitesEquatableArray)
        : groupInterceptSiteGroup.SitesEquatableArray;
    }

    return [.. merged.Select(keyValuePair => new InterceptSiteGroup(keyValuePair.Key, keyValuePair.Value))];
  }

  private sealed record RouteWithLocation(string Pattern, Location Location, RouteDefinition? RouteDefinition);

  private sealed record EndpointWithLocationAndDiagnostics(
    string? Pattern,
    Location Location,
    RouteDefinition? RouteDefinition,
    ImmutableArray<Diagnostic> Diagnostics);

  private sealed record GeneratorModelWithDiagnostics(
    GeneratorModel? GeneratorModel,
    ImmutableArray<Diagnostic> Diagnostics,
    ImmutableHashSet<(string MethodName, InterceptSiteModel Site)> TracedRunAsyncSites,
    bool HasLoggingConfigured);
}
