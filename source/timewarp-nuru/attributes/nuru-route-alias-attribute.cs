#region Purpose
// Attribute that adds extra route patterns invoking the same request as its primary route.
#endregion

#region Design
// Aliases are collected by EndpointExtractor, from the class and from its [NuruRouteGroup]
// bases, and expand into additional routes that dispatch to the same request. Attribute name
// matching is by simple name, so the attribute has no compile-time link to the generator.
// Aliases share the primary route's description rather than carrying their own.
// Use it for common aliases such as "exit", "quit", "q" that all do the same thing; the primary
// pattern comes from [NuruRoute]. Help output shows an alias group together, for example
// "exit, quit, q    Exit the application".
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class NuruRouteAliasAttribute : Attribute
{
  public string[] Aliases { get; }

  public NuruRouteAliasAttribute(params string[] aliases)
  {
    Aliases = aliases ?? [];
  }
}
