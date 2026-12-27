#region Purpose
// Create routes and nested groups for both app and group receivers.
#endregion

#region Design
// Parse only the local pattern. RouteDefinition combines its segments with the
// accumulated prefix. All groups register routes with the originating app.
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
