#region Purpose
// One dispatch spelling of a route, with group words expanded into the parsed segments.
#endregion

#region Design
// The source owns the handler, location and catalog identity. The pattern supplies matching and
// overlap checks. Aliases replace every literal, retaining parameters, options and separators.
// Help and completion use only leading literals. Tool names include literals after parameters too.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class RouteForm
{
  public RouteDefinition SourceRouteDefinition { get; }
  public RouteDefinition PatternRouteDefinition { get; }
  public ImmutableArray<string> GroupWords { get; }
  public ImmutableArray<string> LiteralWords { get; }
  public ImmutableArray<string> Prefix { get; }
  public ImmutableArray<string> MatchWords { get; }
  public int Specificity { get; }

  private RouteForm(RouteDefinition routeDefinition, string? alias)
  {
    SourceRouteDefinition = routeDefinition;
    string? prefix = alias ?? routeDefinition.GroupPrefix;
    GroupWords = string.IsNullOrEmpty(prefix) ? [] : [.. prefix.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    EquatableArray<SegmentDefinition> segmentsEquatableArray =
    [
      .. GroupWords.Select((word, index) => new LiteralDefinition(index, word)),
      .. routeDefinition.SegmentsEquatableArray.Where(segmentDefinition => alias is null || segmentDefinition is not LiteralDefinition)
    ];
    PatternRouteDefinition = routeDefinition with { GroupPrefix = null, SegmentsEquatableArray = segmentsEquatableArray, AliasesEquatableArray = [] };
    Specificity = segmentsEquatableArray.Sum(segmentDefinition => segmentDefinition.SpecificityContribution);
    LiteralWords = [.. segmentsEquatableArray.OfType<LiteralDefinition>().Select(literalDefinition => literalDefinition.Value)];
    Prefix = [.. segmentsEquatableArray.TakeWhile(segmentDefinition => segmentDefinition is LiteralDefinition).Cast<LiteralDefinition>().Select(literalDefinition => literalDefinition.Value)];
    MatchWords = routeDefinition.HasEndOfOptions
      ? [.. segmentsEquatableArray.Where(segmentDefinition => segmentDefinition is LiteralDefinition or EndOfOptionsSeparatorDefinition)
          .Select(segmentDefinition => segmentDefinition is LiteralDefinition literalDefinition ? literalDefinition.Value : "--")]
      : LiteralWords;
  }

  public static IReadOnlyList<RouteForm> Create(RouteDefinition routeDefinition) =>
    [new RouteForm(routeDefinition, null), .. routeDefinition.AliasesEquatableArray.Select(alias => new RouteForm(routeDefinition, alias))];
}
