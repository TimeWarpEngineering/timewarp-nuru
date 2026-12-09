#region Purpose
// Generator model creation, validation, endpoint filtering and intercept site merging
// (NuruGenerator partial).
#endregion

#region Design
// - Apps are deduplicated by BuildLocation, the source location of the Build() call, which uniquely
//   identifies an app.
// - An app with no entry-point call is still emitted when its Build() can be intercepted, so an in- process
//   host can read NuruApp.Capabilities without calling RunAsync().
// - NURU_A003 fires only when apps are built in more than one source file.
// - Each app validates its own fluent routes combined with its filtered endpoints, which catches duplicates
//   between fluent and endpoint definitions.
// - Endpoint filtering priority is FilterGroupTypeNames (DiscoverEndpoints(typeof(...))) first, then explicit
//   Map<T>() calls, then unfiltered DiscoverEndpoints(); with none of these an app gets no endpoints, for
//   test isolation.
// - The FilterGroupTypeNames check must run before the DiscoverEndpoints check because both set
//   DiscoverEndpoints=true.
// - A referenced endpoint found only through Map<T>() belongs to the app that maps it.
// - GroupTypeHierarchy is ordered root to leaf, and GroupPrefix is built in the same order, so a prefix can
//   be sliced by hierarchy index.
// - StripGroupPrefixAboveMatchedType keeps prefixes from the matched type onward; for a root group (index 0)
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
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    bool hasGeneratedMediator = generatedMediatorNamespace is not null;

    List<Diagnostic> allDiagnostics = [];

    foreach (ExtractionResult result in extractionResults)
    {
      allDiagnostics.AddRange(result.Diagnostics);
    }

    allDiagnostics.AddRange(endpointDiagnostics);

    Dictionary<string, AppModel> uniqueApps = [];

    foreach (ExtractionResult result in extractionResults)
    {
      if (result.Model is null || (result.Model.InterceptSitesByMethod.Length == 0 && result.Model.BuildSite is null))
        continue;

      string key = result.Model.BuildLocation ?? "unknown";

      if (!uniqueApps.TryGetValue(key, out AppModel? existingApp))
      {
        AppModel enrichedModel = result.Model with
        {
          HasHelp = true,
          HasConfiguration = result.Model.HasConfiguration || hasConfiguration
        };
        uniqueApps[key] = enrichedModel;
      }
      else
      {
        EquatableArray<InterceptSiteGroup> mergedSites =
          MergeInterceptSites(existingApp.InterceptSitesByMethod, result.Model.InterceptSitesByMethod);
        uniqueApps[key] = existingApp with { InterceptSitesByMethod = mergedSites };
      }
    }

    if (uniqueApps.Count == 0)
      return new GeneratorModelWithDiagnostics(null, [.. allDiagnostics]);

    ImmutableArray<string> userUsings = [.. uniqueApps.Values
      .SelectMany(a => a.UserUsings)
      .Distinct()];

    ImmutableArray<RouteDefinition> allEndpoints = [.. endpoints
      .OfType<RouteDefinition>()
      .DistinctBy(route => route.Handler.FullTypeName ?? route.EffectivePattern)];

    int appFileCount = DiscoverEndpointsValidator.CountAppFiles(uniqueApps.Values);

    foreach (AppModel app in uniqueApps.Values)
    {
      ImmutableArray<RouteDefinition> endpointsForApp = FilterEndpointsForApp(app, allEndpoints);

      allDiagnostics.AddRange(
        DiscoverEndpointsValidator.Validate(app, endpointsForApp.Length, appFileCount, compilation));

      ImmutableArray<RouteDefinition> combinedRoutes = [.. app.Routes.Concat(endpointsForApp)];

      ImmutableArray<Diagnostic> validationDiagnostics = ModelValidator.Validate(
        app with { Routes = combinedRoutes },
        routeLocations,
        app.ExtensionMethods,
        hasGeneratedMediator,
        compilation);

      allDiagnostics.AddRange(validationDiagnostics);
    }

    GeneratorModel model = new(
      Apps: [.. uniqueApps.Values],
      UserUsings: userUsings,
      Endpoints: allEndpoints,
      Version: assemblyMetadata.Version,
      CommitHash: assemblyMetadata.CommitHash,
      CommitDate: assemblyMetadata.CommitDate,
      GeneratedMediatorNamespace: generatedMediatorNamespace,
      ProblemRendererTypeName: EndpointExtractor.FindProblemRenderer(compilation));

    return new GeneratorModelWithDiagnostics(model, [.. allDiagnostics]);
  }

  private static ImmutableArray<RouteDefinition> FilterEndpointsForApp
  (
    AppModel app,
    ImmutableArray<RouteDefinition> allEndpoints
  )
  {
    if (!app.FilterGroupTypeNames.IsDefaultOrEmpty && app.FilterGroupTypeNames.Length > 0)
    {
      return
      [
        .. allEndpoints
          .Where(e => !e.IsExplicitOnly && MatchesFilterGroupType(e, app.FilterGroupTypeNames))
          .Select(e => StripGroupPrefixAboveMatchedType(e, app.FilterGroupTypeNames))
      ];
    }

    if (!app.ExplicitEndpointTypes.IsDefaultOrEmpty && app.ExplicitEndpointTypes.Length > 0)
    {
      return
      [
        .. allEndpoints.Where
        (
          e => app.ExplicitEndpointTypes.Any
          (
            t => e.Handler.FullTypeName?.EndsWith(t, StringComparison.Ordinal) == true ||
                 e.Handler.FullTypeName == t
          )
        )
      ];
    }

    if (app.DiscoverEndpoints)
      return [.. allEndpoints.Where(static e => !e.IsExplicitOnly)];

    return [];
  }

  private static bool MatchesFilterGroupType
  (
    RouteDefinition endpoint,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpoint.GroupTypeHierarchy.IsDefaultOrEmpty)
      return false;

    return endpoint.GroupTypeHierarchy.Any(typeName =>
      filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)));
  }

  private static RouteDefinition StripGroupPrefixAboveMatchedType
  (
    RouteDefinition endpoint,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpoint.GroupTypeHierarchy.IsDefaultOrEmpty || string.IsNullOrEmpty(endpoint.GroupPrefix))
    {
      return endpoint;
    }

    int? matchedIndex = null;
    for (int i = 0; i < endpoint.GroupTypeHierarchy.Length; i++)
    {
      string typeName = endpoint.GroupTypeHierarchy[i];
      if (filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)))
      {
        matchedIndex = i;
        break;
      }
    }

    if (matchedIndex is null)
    {
      return endpoint;
    }

    string[] allPrefixes = endpoint.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    if (matchedIndex.Value >= allPrefixes.Length)
    {
      return endpoint.WithStrippedGroupPrefix(null);
    }

    int startIndex = matchedIndex.Value == 0
      ? matchedIndex.Value + 1
      : matchedIndex.Value;
    string[] effectivePrefixes = allPrefixes[startIndex..];
    string? effectivePrefix = effectivePrefixes.Length > 0
      ? string.Join(" ", effectivePrefixes)
      : null;

    return endpoint.WithStrippedGroupPrefix(effectivePrefix);
  }

  private static EquatableArray<InterceptSiteGroup> MergeInterceptSites(
    EquatableArray<InterceptSiteGroup> a,
    EquatableArray<InterceptSiteGroup> b)
  {
    Dictionary<string, EquatableArray<InterceptSiteModel>> merged = [];
    foreach (InterceptSiteGroup group in a)
      merged[group.MethodName] = group.Sites;

    foreach (InterceptSiteGroup group in b)
    {
      merged[group.MethodName] = merged.TryGetValue(group.MethodName, out EquatableArray<InterceptSiteModel> existing)
        ? existing.AddRange(group.Sites)
        : group.Sites;
    }

    return [.. merged.Select(kvp => new InterceptSiteGroup(kvp.Key, kvp.Value))];
  }

  private sealed record RouteWithLocation(string Pattern, Location Location, RouteDefinition? Route);

  private sealed record EndpointWithLocationAndDiagnostics(
    string? Pattern,
    Location Location,
    RouteDefinition? Route,
    ImmutableArray<Diagnostic> Diagnostics);

  private sealed record GeneratorModelWithDiagnostics(GeneratorModel? Model, ImmutableArray<Diagnostic> Diagnostics);
}
