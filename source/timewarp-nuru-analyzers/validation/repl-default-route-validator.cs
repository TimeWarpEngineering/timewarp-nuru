#region Purpose
// Detects NURU_R004: REPL AutoStartWhenEmpty makes a top-level default route unreachable.
// Reports NURU_R006 when a REPL built-in intercepts a route spelling.
#endregion

#region Design
// HandleReplBuiltIn consumes key-bindings with any arguments and the other commands only
// as single tokens. Check each dispatch spelling, including aliases and group prefixes.
// EmitInteractiveFlag checks routeArgs.Length == 0 and starts the REPL before user routes
// are matched. A top-level "" route that matches that empty list is unreachable.
// A "" route inside a group still requires its prefix, so it does not conflict.
// A handler-bound flag accepts omission even without a trailing ?. An unbound flag
// without ? is a required discriminator.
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

    if (!appModel.HasRepl)
      return [];

    List<Diagnostic> diagnostics = [];

    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      if (appModel.AutoStartWhenEmpty && IsTopLevelDefaultRoute(routeDefinition))
      {
        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.ReplAutoStartConflictsWithDefaultRouteDiagnosticDescriptor,
          RouteLocationLookup.FindOrNone(routeDefinition, routeLocations)));
      }

      foreach (RouteForm routeForm in routeDefinition.WordForms)
      {
        if (!ConflictsWithBuiltIn(routeForm))
          continue;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.ReplBuiltInConflictDiagnosticDescriptor,
          RouteLocationLookup.FindOrNone(routeDefinition, routeLocations),
          routeForm.Prefix[0],
          routeDefinition.FullPattern));
      }
    }

    return [.. diagnostics];
  }

  private static bool ConflictsWithBuiltIn(RouteForm routeForm) =>
    routeForm.Prefix is ["key-bindings", ..]
    || (routeForm.Prefix is ["exit" or "quit" or "q" or "clear" or "cls" or "history" or "clear-history"]
        && routeForm.MatchWords.Length == 1
        && AcceptsNoArguments(routeForm.SourceRouteDefinition));

  private static bool IsTopLevelDefaultRoute(RouteDefinition routeDefinition) =>
    string.IsNullOrEmpty(routeDefinition.GroupPrefix)
    && string.IsNullOrEmpty(routeDefinition.OriginalPattern)
    && AcceptsNoArguments(routeDefinition);

  private static bool AcceptsNoArguments(RouteDefinition routeDefinition) =>
    !routeDefinition.Parameters.Any(parameterDefinition => !parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll)
    && !routeDefinition.Options.Any(optionDefinition =>
      !optionDefinition.IsOptional && !(optionDefinition.IsFlag && optionDefinition.IsFlagBound(routeDefinition)));
}
