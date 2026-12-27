#region Purpose
// Create routes and nested groups for both app and group receivers.
#endregion

#region Design
// The interpreter passes Map the parsed local pattern and reports invalid patterns.
// RouteDefinition.PositionalMatchSegments prepends the accumulated group prefix to
// the local segments. All groups register valid routes with the originating app.
#endregion

namespace TimeWarp.Nuru.Generators;

internal abstract class IrRouteSource(string? accumulatedPrefix = null)
{
  internal abstract Action<RouteDefinition> RegisterRoute { get; }

  public IrRouteBuilder Map(string pattern, PatternParseResult patternParseResult)
  {
    return new IrRouteBuilder(this, pattern, patternParseResult.Segments, accumulatedPrefix, patternParseResult.Success);
  }

  public IrGroupBuilder WithGroupPrefix(string prefix) =>
    new(this, accumulatedPrefix is null ? prefix : $"{accumulatedPrefix} {prefix}");
}
