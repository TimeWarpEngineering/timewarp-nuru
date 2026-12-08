#region Purpose
// Generator model for one route group's description from [NuruRouteGroup(Description = ...)].
#endregion

namespace TimeWarp.Nuru.Generators;

/// <summary>
/// Design-time representation of a route group description.
/// </summary>
/// <param name="Prefix">
/// The group's full prefix from the root group down to this group, space-separated
/// (for example <c>admin</c> or <c>admin config</c>). Matches <see cref="RouteDefinition.GroupPrefix"/>
/// for routes declared directly in that group.
/// </param>
/// <param name="Description">The non-blank group description.</param>
public sealed record GroupDescriptionDefinition(
  string Prefix,
  string Description);
