#region Purpose
// Reports NURU_R005 when a user option's long form is json-args, which is reserved.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class ReservedJsonArgsValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];

    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        if (!string.Equals(optionDefinition.LongForm, "json-args", StringComparison.Ordinal))
          continue;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.ReservedJsonArgumentsOptionDiagnosticDescriptor,
          RouteLocationLookup.FindOrNone(routeDefinition, routeLocations),
          routeDefinition.FullPattern));
      }
    }

    return [.. diagnostics];
  }
}
