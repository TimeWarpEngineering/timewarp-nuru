#region Purpose
// Resolves the source location of a route's pattern string so diagnostics point at the right place.
#endregion

#region Design
// - Fluent `Map("...")` locations are keyed by the string literal, which is OriginalPattern; EffectivePattern
//   can differ (group prefix, descriptions, `{tag?:int}` vs `{tag:int?}`), so fluent lookup tries the source
//   forms first.
// - `[NuruRoute]` locations are keyed by EffectivePattern because the attribute is one literal and property
//   segments are appended.
// - Command-kind routes must not try OriginalPattern first, or a fluent `Map("")` beside `[NuruRoute("")]`
//   with `{name?}` would claim the endpoint's location.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class RouteLocationLookup
{
  public static Location? Find(RouteDefinition routeDefinition, IReadOnlyDictionary<string, Location> routeLocations)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command)
    {
      return routeLocations.TryGetValue(routeDefinition.EffectivePattern, out Location? endpointLocation)
        ? endpointLocation
        : null;
    }

    if (routeLocations.TryGetValue(routeDefinition.OriginalPattern, out Location? originalLocation))
      return originalLocation;

    if (routeLocations.TryGetValue(routeDefinition.FullPattern, out Location? fullLocation))
      return fullLocation;

    if (routeLocations.TryGetValue(routeDefinition.EffectivePattern, out Location? effectiveLocation))
      return effectiveLocation;

    return null;
  }

  public static Location FindOrNone(RouteDefinition routeDefinition, IReadOnlyDictionary<string, Location> routeLocations) =>
    Find(routeDefinition, routeLocations) ?? Location.None;
}
