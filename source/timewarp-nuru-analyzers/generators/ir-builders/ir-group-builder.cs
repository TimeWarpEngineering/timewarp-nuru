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

public sealed class IrGroupBuilder<TParent> : IIrGroupBuilder
{
  private readonly TParent Parent;
  private readonly string AccumulatedPrefix;
  private readonly Action<RouteDefinition> RegisterRoute;

  internal IrGroupBuilder(
    TParent parent,
    string accumulatedPrefix,
    Action<RouteDefinition> registerRoute)
  {
    Parent = parent;
    AccumulatedPrefix = accumulatedPrefix;
    RegisterRoute = registerRoute;
  }

  public IIrRouteBuilder Map(string pattern)
  {
    PatternParseResult patternParseResult = PatternStringExtractor.ExtractSegmentsWithErrors(pattern);
    return new IrRouteBuilder<IrGroupBuilder<TParent>>(this, pattern, patternParseResult.Segments, RegisterRoute, AccumulatedPrefix, patternParseResult.Success);
  }

  public IIrGroupBuilder WithGroupPrefix(string prefix)
  {
    string newPrefix = $"{AccumulatedPrefix} {prefix}";
    return new IrGroupBuilder<IrGroupBuilder<TParent>>(this, newPrefix, RegisterRoute);
  }

  public TParent Done() => Parent;

  object IIrGroupBuilder.Done() => Done()!;
}
