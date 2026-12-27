#region Purpose
// Descriptors for NURU_R route overlap diagnostics produced by cross-route analysis.
#endregion

#region Design
// - R001 covers both typed vs untyped (`{id:int}` vs `{id}`) and different types (`{id:int}` vs `{id:guid}`)
//   at the same structure.
// - R004 exists because the generated interceptor starts the REPL when `routeArgs.Length == 0` before user
//   routes are matched, so a top-level `""` route can never run.
// - R005 flags a user option whose long form is the reserved built-in `json-args`; user routes may still
//   override `--help`.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  internal const string OverlapCategory = "RoutePattern.Overlap";

  public static readonly DiagnosticDescriptor OverlappingTypeConstraintsDiagnosticDescriptor = new(
      id: "NURU_R001",
      title: "Overlapping routes with different type constraints",
      messageFormat: "Routes '{0}' and '{1}' have the same structure with different type constraints. Type conversion failures produce errors, not fallback to other routes. Use explicit subcommands or flags instead.",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Routes with the same literal and parameter structure but different type constraints create ambiguous behavior. " +
                   "When type conversion fails, the framework emits a clear error message rather than falling back to another route. " +
                   "Use explicit subcommands (e.g., 'get-by-id {id:int}' vs 'get-by-name {name}') or flags (e.g., 'get --id {id:int}' vs 'get --name {name}') instead.");

  public static readonly DiagnosticDescriptor DuplicateRoutePatternDiagnosticDescriptor = new(
      id: "NURU_R002",
      title: "Duplicate route pattern",
      messageFormat: "Route pattern '{0}' is defined multiple times. Each route pattern must be unique within an application.",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The same route pattern cannot be defined more than once within an application. " +
                   "This can happen when a fluent route (.Map()) has the same pattern as an endpoint ([NuruRoute]), " +
                   "or when the same pattern is registered multiple times via the fluent API.");

  public static readonly DiagnosticDescriptor UnreachableRouteDiagnosticDescriptor = new(
      id: "NURU_R003",
      title: "Unreachable route",
      messageFormat: "Route '{0}' is unreachable. Route '{1}' (defined at {4}) will match all the same inputs with equal or higher specificity ({2} vs {3} points).",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A route is unreachable when another route with equal or higher specificity matches all the same inputs. " +
                   "This happens when two routes have the same required structure (literals and required parameters) but one has " +
                   "additional optional elements (options, optional parameters). The route with higher specificity will always " +
                   "be matched first, making the lower specificity route dead code. Consider removing the unreachable route or " +
                   "differentiating the patterns.");

  public static readonly DiagnosticDescriptor ReplAutoStartConflictsWithDefaultRouteDiagnosticDescriptor = new(
      id: "NURU_R004",
      title: "REPL AutoStartWhenEmpty conflicts with default route",
      messageFormat: "REPL AutoStartWhenEmpty makes the default route unreachable; remove the default route or disable AutoStartWhenEmpty",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "When AutoStartWhenEmpty is true, an empty argument list starts the REPL before any user route is matched. " +
                   "A top-level default route (pattern \"\") that matches that same empty argument list can never run. " +
                   "A \"\" route inside a group does not conflict, because the group prefix is required. " +
                   "A \"\" route with a required positional parameter or required option does not match an empty argument list, so it does not conflict. " +
                   "Remove the default route, or set AutoStartWhenEmpty to false and start the REPL with --interactive or -i.");

  public static readonly DiagnosticDescriptor ReservedJsonArgumentsOptionDiagnosticDescriptor = new(
      id: "NURU_R005",
      title: "Option long form json-args is reserved",
      messageFormat: "Option long form 'json-args' on route '{0}' is reserved. --json-args is a built-in and cannot be a user option.",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "--json-args is peeled from the original argument list before user routes run. " +
                   "A user option whose long form is json-args would claim that flag. " +
                   "Rename the option. There is no short form to use instead.");

  public static readonly DiagnosticDescriptor ReplBuiltInConflictDiagnosticDescriptor = new(
      id: "NURU_R006",
      title: "Built-in REPL command hides a route",
      messageFormat: "The REPL handles '{0}' before dispatching route '{1}'. Rename the route or alias to avoid the conflict.",
      category: OverlapCategory,
      defaultSeverity: DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Built-in commands take precedence in interactive sessions. The route remains available from the command line.");
}
