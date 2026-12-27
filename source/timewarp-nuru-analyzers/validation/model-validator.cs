#region Purpose
// Orchestrates validation of an AppModel: runs all validators and collects their diagnostics.
#endregion

#region Design
// - Validators run in a fixed order: overlap, REPL conflicts (R004, R006), reserved json-args (R005), unknown
//   type constraint (S010), service validation, then extension-method validation (NURU052).
// - Extension-method validation runs only when extension method calls were detected during service
//   extraction.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class ModelValidator
{
  public static ImmutableArray<RouteDefinition> ValidatePatterns(
    IEnumerable<RouteDefinition> routes,
    IReadOnlyDictionary<string, Location> routeLocations,
    List<Diagnostic> diagnostics)
  {
    ImmutableArray<RouteDefinition>.Builder validRoutesBuilder = ImmutableArray.CreateBuilder<RouteDefinition>();
    foreach (RouteDefinition routeDefinition in routes)
    {
      RoutePatternValidator routePatternValidator = new(RouteLocationLookup.FindOrNone(routeDefinition, routeLocations), diagnostics);
      if (routePatternValidator.IsValid(routeDefinition))
        validRoutesBuilder.Add(routeDefinition);
    }

    return validRoutesBuilder.ToImmutable();
  }

  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    IReadOnlyDictionary<string, Location> routeLocations,
    ImmutableArray<ExtensionMethodCall> extensionMethods = default,
    bool hasGeneratedMediator = false,
    Compilation? compilation = null)
  {
    ArgumentNullException.ThrowIfNull(appModel);
    ArgumentNullException.ThrowIfNull(routeLocations);

    List<Diagnostic> diagnostics = [];

    ImmutableArray<Diagnostic> overlapDiagnostics = OverlapValidator.Validate(appModel.RoutesEquatableArray, routeLocations);
    diagnostics.AddRange(overlapDiagnostics);

    ImmutableArray<Diagnostic> replDefaultRouteDiagnostics =
      ReplDefaultRouteValidator.Validate(appModel, routeLocations);
    diagnostics.AddRange(replDefaultRouteDiagnostics);

    ImmutableArray<Diagnostic> reservedJsonArgsDiagnostics =
      ReservedJsonArgsValidator.Validate(appModel, routeLocations);
    diagnostics.AddRange(reservedJsonArgsDiagnostics);

    ImmutableArray<Diagnostic> unknownConstraintDiagnostics =
      UnknownTypeConstraintValidator.Validate(appModel, routeLocations);
    diagnostics.AddRange(unknownConstraintDiagnostics);

    ImmutableArray<Diagnostic> serviceDiagnostics = ServiceValidator.Validate(
      appModel,
      routeLocations,
      hasGeneratedMediator,
      compilation);
    diagnostics.AddRange(serviceDiagnostics);

    if (!extensionMethods.IsDefaultOrEmpty)
    {
      ImmutableArray<Diagnostic> extensionDiagnostics = ServiceValidator.ValidateExtensionMethods(
        extensionMethods,
        appModel.UseMicrosoftDependencyInjection,
        compilation);
      diagnostics.AddRange(extensionDiagnostics);
    }

    return [.. diagnostics];
  }
}
