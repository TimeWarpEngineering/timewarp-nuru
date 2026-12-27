#region Purpose
// Attribute that registers a request class as a route endpoint with a single-literal pattern.
#endregion

#region Design
// The pattern is restricted to a single literal or empty string (diagnostic on violation):
// multi-word prefixes belong to [NuruRouteGroup], positionals to [Parameter], flags to [Option].
// That split keeps each route's shape readable from its class instead of from a pattern string.
// The attribute is not inherited, so a derived request is not a route unless it declares one.
// EndpointExtractor matches it by name; there is no runtime reflection.
// Use "" for the default route. Multi-word patterns and parameters are rejected (NURU_A001); use
// [NuruRouteGroup] on a base class for sub-command prefixes. Parameters and options come from
// properties marked [Parameter] and [Option]. When the class inherits a [NuruRouteGroup] base, the
// group prefix is prepended to this pattern. The generator emits interceptors that match routes and
// invoke their handlers.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class NuruRouteAttribute : Attribute
{
  public string Pattern { get; }

  public string? Description { get; set; }

  public NuruRouteAttribute(string pattern = "")
  {
    Pattern = pattern ?? string.Empty;
  }
}
