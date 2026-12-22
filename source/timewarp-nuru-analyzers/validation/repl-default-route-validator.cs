#region Purpose
// Detects NURU_R004: REPL AutoStartWhenEmpty makes a top-level default route unreachable.
#endregion

#region Design
// EmitInteractiveFlag checks routeArgs.Length == 0 and starts the REPL before user routes
// are matched. A top-level "" route that matches that empty list is unreachable.
// A "" route inside a group still requires its prefix, so it does not conflict.
// A required parameter or required option does not match length 0, so it does not conflict.
// - IsTopLevelDefaultRoute mirrors the matcher's skip: required non-catch-all parameters raise
//   minPositionalArgs and a missing required option jumps to route_skip, so length 0 never selects those
//   routes.
// - Catch-all parameters can bind an empty remainder, so such a route still conflicts.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class ReplDefaultRouteValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    ArgumentNullException.ThrowIfNull(appModel);
    ArgumentNullException.ThrowIfNull(routeLocations);

    if (!appModel.HasRepl || appModel.OptionsReplModel is not { AutoStartWhenEmpty: true })
      return [];

    List<Diagnostic> diagnostics = [];

    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      if (!IsTopLevelDefaultRoute(routeDefinition))
        continue;

      Location location = RouteLocationLookup.FindOrNone(routeDefinition, routeLocations);

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ReplAutoStartConflictsWithDefaultRouteDiagnosticDescriptor,
        location));
    }

    return [.. diagnostics];
  }

  private static bool IsTopLevelDefaultRoute(RouteDefinition routeDefinition)
  {
    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix) || !string.IsNullOrEmpty(routeDefinition.OriginalPattern))
      return false;

    if (routeDefinition.Parameters.Any(parameterDefinition => !parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll))
      return false;

    return !routeDefinition.Options.Any(optionDefinition => !optionDefinition.IsOptional);
  }
}
