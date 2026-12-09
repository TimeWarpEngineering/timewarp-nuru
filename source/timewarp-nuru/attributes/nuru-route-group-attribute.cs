#region Purpose
// Attribute that defines a route group prefix on a base class that request classes inherit from.
#endregion

#region Design
// Placed on a base class: EndpointExtractor walks a request's base-class chain to build the
// full prefix, so nested groups are nested base classes. The group is carried by inheritance
// instead of repetition, which is also how group options and group aliases reach every member
// route. Inherited = true is required for that chain to be visible on derived requests.
// The prefix is literal segments only; no parameters or options.
// The group prefix is prepended to the pattern of the [NuruRoute] on each inheriting request, for
// example "docker" or "git remote". Shared options are declared with [GroupOption] on base-class
// properties and are included in every route of the group. Description is the group's help text.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class NuruRouteGroupAttribute : Attribute
{
  public string Prefix { get; }

  public string? Description { get; set; }

  public NuruRouteGroupAttribute(string prefix)
  {
    Prefix = prefix ?? throw new ArgumentNullException(nameof(prefix));
  }
}
