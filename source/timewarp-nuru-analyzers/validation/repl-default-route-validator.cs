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
    AppModel model,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    ArgumentNullException.ThrowIfNull(model);
    ArgumentNullException.ThrowIfNull(routeLocations);

    if (!model.HasRepl || model.ReplOptions is not { AutoStartWhenEmpty: true })
      return [];

    List<Diagnostic> diagnostics = [];

    foreach (RouteDefinition route in model.Routes)
    {
      if (!IsTopLevelDefaultRoute(route))
        continue;

      Location location = RouteLocationLookup.FindOrNone(route, routeLocations);

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ReplAutoStartConflictsWithDefaultRoute,
        location));
    }

    return [.. diagnostics];
  }

  private static bool IsTopLevelDefaultRoute(RouteDefinition route)
  {
    if (!string.IsNullOrEmpty(route.GroupPrefix) || !string.IsNullOrEmpty(route.OriginalPattern))
      return false;

    if (route.Parameters.Any(parameter => !parameter.IsOptional && !parameter.IsCatchAll))
      return false;

    return !route.Options.Any(option => !option.IsOptional);
  }
}
