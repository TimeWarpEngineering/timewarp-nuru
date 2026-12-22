#region Purpose
// Compiled route pattern broken into components for efficient matching against arguments.
#endregion

#region Design
// Segments keep the pattern's positional order, since matching is sequential; the positional and
// option views are derived from it and cached with the field keyword rather than stored separately,
// so there is one source of truth. MessageType defaults to Command, the safest assumption for agents
// (see MessageType). Specificity orders competing routes: higher is tried first.
// CatchAllParameterName and IsRawCatchAll describe the trailing catch-all, if any. Positional and
// option views exist for older call sites and are computed once on first access.
#endregion

namespace TimeWarp.Nuru;

public class CompiledRoute
{
  public required IReadOnlyList<RouteMatcher> Segments { get; set; }

  public MessageType MessageType { get; set; } = MessageType.Command;

  public string? CatchAllParameterName { get; set; }

  public bool HasCatchAll => CatchAllParameterName is not null;

  public bool IsRawCatchAll => Segments.OfType<ParameterMatcher>().Any(parameterMatcher => parameterMatcher.IsRaw);

  public int Specificity { get; set; }

  public IReadOnlyList<RouteMatcher> PositionalMatchers =>
    field ??= Segments.Where(routeMatcher => routeMatcher is not OptionMatcher).ToArray();

  public IReadOnlyList<OptionMatcher> OptionMatchers =>
    field ??= Segments.OfType<OptionMatcher>().ToArray();

  public IReadOnlyList<OptionMatcher> RepeatedOptions =>
    field ??= OptionMatchers.Where(optionMatcher => optionMatcher.IsRepeated).ToArray();
}
