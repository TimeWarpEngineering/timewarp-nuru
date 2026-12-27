#region Purpose
// IR builder for nested route groups with prefix accumulation.
#endregion

#region Design
// Mirrors runtime GroupBuilder<TParent> for semantic interpretation.
// Groups accumulate prefixes: "admin" + "config" = "admin config".
// Routes within a group have the accumulated prefix prepended.
// - Map extracts segments from the pattern only, without the prefix. The group prefix is stored separately
//   and prepended by RouteDefinition.PositionalMatchSegments.
// - An invalid pattern is reported as a diagnostic by the interpreter and is never registered.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class IrGroupBuilder(IrRouteSource parentIrRouteSource, string accumulatedPrefix) : IrRouteSource(accumulatedPrefix)
{
  internal override Action<RouteDefinition> RegisterRoute { get; } = parentIrRouteSource.RegisterRoute;

  public IrRouteSource Done() => parentIrRouteSource;
}
