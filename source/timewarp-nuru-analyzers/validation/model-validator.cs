#region Purpose
// Orchestrates validation of an AppModel: runs all validators and collects their diagnostics.
#endregion

#region Design
// - Validators run in a fixed order: overlap, REPL default route (R004), reserved json-args (R005), unknown
//   type constraint (S010), service validation, then extension-method validation (NURU052).
// - Extension-method validation runs only when extension method calls were detected during service
//   extraction.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class ModelValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    AppModel model,
    IReadOnlyDictionary<string, Location> routeLocations,
    ImmutableArray<ExtensionMethodCall> extensionMethods = default,
    bool hasGeneratedMediator = false,
    Compilation? compilation = null)
  {
    ArgumentNullException.ThrowIfNull(model);
    ArgumentNullException.ThrowIfNull(routeLocations);

    List<Diagnostic> diagnostics = [];

    ImmutableArray<Diagnostic> overlapDiagnostics = OverlapValidator.Validate(model.Routes, routeLocations);
    diagnostics.AddRange(overlapDiagnostics);

    ImmutableArray<Diagnostic> replDefaultRouteDiagnostics =
      ReplDefaultRouteValidator.Validate(model, routeLocations);
    diagnostics.AddRange(replDefaultRouteDiagnostics);

    ImmutableArray<Diagnostic> reservedJsonArgsDiagnostics =
      ReservedJsonArgsValidator.Validate(model, routeLocations);
    diagnostics.AddRange(reservedJsonArgsDiagnostics);

    ImmutableArray<Diagnostic> unknownConstraintDiagnostics =
      UnknownTypeConstraintValidator.Validate(model, routeLocations);
    diagnostics.AddRange(unknownConstraintDiagnostics);

    ImmutableArray<Diagnostic> serviceDiagnostics = ServiceValidator.Validate(
      model,
      routeLocations,
      hasGeneratedMediator,
      compilation);
    diagnostics.AddRange(serviceDiagnostics);

    if (!extensionMethods.IsDefaultOrEmpty)
    {
      ImmutableArray<Diagnostic> extensionDiagnostics = ServiceValidator.ValidateExtensionMethods(
        extensionMethods,
        model.UseMicrosoftDependencyInjection,
        compilation);
      diagnostics.AddRange(extensionDiagnostics);
    }

    return [.. diagnostics];
  }
}
