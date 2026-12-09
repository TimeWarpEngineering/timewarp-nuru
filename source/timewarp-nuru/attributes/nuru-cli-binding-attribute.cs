#region Purpose
// Attribute carrying Nuru's CLI binding overrides (such as the group path) for an `[Operation]` request.
#endregion

#region Design
// Exists because the TimeWarp.Contracts CliOperationBinding carries Pattern only, and the group
// path is a Nuru concern. OperationEndpointExtractor applies Group only when no [NuruRouteGroup]
// prefix is inherited, so one source of group path wins and the two never concatenate.
// Inherited = true lets a base request class carry the binding for its derivatives.
// Group path precedence: a containing [NuruRouteGroup] wins, otherwise Group, otherwise the endpoint is
// ungrouped. Group is one route-group prefix; several literals are separated by spaces, as in a
// [NuruRouteGroup] prefix. Nested prefixes stay on [NuruRouteGroup] base classes.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class NuruCliBindingAttribute : Attribute
{
  public string? Group { get; set; }
}
