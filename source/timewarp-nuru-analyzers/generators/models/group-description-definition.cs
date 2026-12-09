#region Purpose
// Generator model for one route group's description from [NuruRouteGroup(Description = ...)].
#endregion

#region Design
// - `Prefix` is the full space-separated group path from the root (e.g. `admin config`); it matches
//   `RouteDefinition.GroupPrefix` for routes declared directly in that group.
// - `Description` is never blank.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record GroupDescriptionDefinition(
  string Prefix,
  string Description);
