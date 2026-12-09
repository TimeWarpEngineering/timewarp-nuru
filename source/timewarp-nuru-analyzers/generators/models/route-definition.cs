#region Purpose
// Compile-time model of a complete route definition, consumed only by the source generator.
#endregion

#region Design
// - `MessageType` is one of `Query`, `Command`, `IdempotentCommand` or `Unspecified`.
// - `FullPattern` is `GroupPrefix` plus `OriginalPattern`; `EffectivePattern` is rebuilt from segments, so
//   for an endpoint it includes the parameters and options taken from its properties.
// - `Literals` and `PositionalMatchSegments` prepend the group prefix words as literals and renumber
//   positions; the matcher emitter relies on that positional order. `PositionalMatchSegments` also includes
//   the `--` separator.
// - `HasEndOfOptions` means the `--` must be present in the input and is matched as part of the route.
// - `HasRawCatchAll` (`{**name}`) hands the handler every remaining token, including option-shaped ones.
// - `Implements` declares filter interfaces for delegate routes (`.Implements<T>()`); for endpoints the
//   command class's own interfaces are used.
// - `Destructive` and `OpenWorld` are the endpoint class's `TimeWarp.Contracts` attribute values; null means
//   the attribute is absent (`Destructive` can also be an explicit false).
// - `IsLocalOnly` means a served app never forwards the route; `IsExclusive` means its calls take the app's
//   exclusive gate.
// - `GroupPath` holds metadata-only group segments from `[Operation(Group = ...)]` and is not part of the
//   pattern; `CatalogGroupPath` uses it when set, otherwise the `GroupPrefix` words.
// - `Title` is the operation's title or the route class's `[DisplayName]`; null when unset or blank.
// - `GroupDescriptions` are keyed by each group's full prefix, root to leaf; `FindGroupDescription` compares
//   ignoring case.
// - `WithStrippedGroupPrefix` drops leading prefix words for subset CLI editions; `GroupDescriptions` keys
//   drop the same words and a group whose prefix is dropped entirely loses its description.
// - `IsExplicitOnly` marks a referenced-assembly endpoint found only through `Map<T>()`;
//   `DiscoverEndpoints()` skips it.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record RouteDefinition(
  string OriginalPattern,
  EquatableArray<SegmentDefinition> Segments,
  string MessageType,
  string? Description,
  HandlerDefinition Handler,
  PipelineDefinition? Pipeline,
  EquatableArray<string> Aliases,
  string? GroupPrefix,
  int ComputedSpecificity,
  int Order,
  EquatableArray<InterfaceImplementationDefinition> Implements = default,
  EquatableArray<string> GroupTypeHierarchy = default,
  EquatableArray<ExampleDefinition> Examples = default,
  bool? Destructive = null,
  bool IsLocalOnly = false,
  EquatableArray<string> GroupPath = default,
  bool IsExclusive = false,
  bool? OpenWorld = null,
  string? Title = null,
  bool IsExplicitOnly = false,
  EquatableArray<GroupDescriptionDefinition> GroupDescriptions = default)
{
  public static RouteDefinition Create(
    string originalPattern,
    EquatableArray<SegmentDefinition> segments,
    HandlerDefinition handler,
    string messageType = "Unspecified",
    string? description = null,
    PipelineDefinition? pipeline = null,
    EquatableArray<string>? aliases = null,
    string? groupPrefix = null,
    int computedSpecificity = 0,
    int order = 0,
    EquatableArray<InterfaceImplementationDefinition>? implements = null,
    EquatableArray<string>? groupTypeHierarchy = null,
    EquatableArray<ExampleDefinition>? examples = null,
    bool? destructive = null,
    bool isLocalOnly = false,
    EquatableArray<string>? groupPath = null,
    bool isExclusive = false,
    bool? openWorld = null,
    string? title = null,
    EquatableArray<GroupDescriptionDefinition>? groupDescriptions = null)
  {
    return new RouteDefinition(
      OriginalPattern: originalPattern,
      Segments: segments,
      MessageType: messageType,
      Description: description,
      Handler: handler,
      Pipeline: pipeline,
      Aliases: aliases ?? [],
      GroupPrefix: groupPrefix,
      ComputedSpecificity: computedSpecificity,
      Order: order,
      Implements: implements ?? [],
      GroupTypeHierarchy: groupTypeHierarchy ?? [],
      Examples: examples ?? [],
      Destructive: destructive,
      IsLocalOnly: isLocalOnly,
      GroupPath: groupPath ?? [],
      IsExclusive: isExclusive,
      OpenWorld: openWorld,
      Title: title,
      GroupDescriptions: groupDescriptions ?? []);
  }

  public IReadOnlyList<string> CatalogGroupPath
  {
    get
    {
      if (!GroupPath.IsDefaultOrEmpty)
        return GroupPath;

      return string.IsNullOrEmpty(GroupPrefix)
        ? []
        : GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
  }

  public string? FindGroupDescription(string prefix)
  {
    if (GroupDescriptions.IsDefaultOrEmpty)
      return null;

    foreach (GroupDescriptionDefinition group in GroupDescriptions)
    {
      if (string.Equals(group.Prefix, prefix, StringComparison.OrdinalIgnoreCase))
        return group.Description;
    }

    return null;
  }

  public RouteDefinition WithStrippedGroupPrefix(string? effectivePrefix)
  {
    int removed = CountWords(GroupPrefix) - CountWords(effectivePrefix);
    if (GroupDescriptions.IsDefaultOrEmpty || removed <= 0)
      return this with { GroupPrefix = effectivePrefix };

    ImmutableArray<GroupDescriptionDefinition>.Builder kept = ImmutableArray.CreateBuilder<GroupDescriptionDefinition>();
    foreach (GroupDescriptionDefinition group in GroupDescriptions)
    {
      string[] words = group.Prefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (words.Length > removed)
        kept.Add(group with { Prefix = string.Join(" ", words[removed..]) });
    }

    return this with { GroupPrefix = effectivePrefix, GroupDescriptions = kept.ToImmutable() };
  }

  private static int CountWords(string? prefix) =>
    string.IsNullOrEmpty(prefix) ? 0 : prefix.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

  public string FullPattern => string.IsNullOrEmpty(GroupPrefix)
    ? OriginalPattern
    : $"{GroupPrefix} {OriginalPattern}";

  public string EffectivePattern
  {
    get
    {
      StringBuilder sb = new();

      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        sb.Append(GroupPrefix);
      }

      foreach (SegmentDefinition segment in Segments)
      {
        if (sb.Length > 0)
          sb.Append(' ');

        switch (segment)
        {
          case LiteralDefinition literal:
            sb.Append(literal.Value);
            break;
          case ParameterDefinition param:
            sb.Append(param.PatternSyntax);
            break;
          case OptionDefinition option:
            sb.Append(option.PatternSyntax);
            break;
          case EndOfOptionsSeparatorDefinition:
            sb.Append("--");
            break;
        }
      }

      return sb.ToString();
    }
  }

  public IEnumerable<LiteralDefinition> Literals
  {
    get
    {
      int position = 0;

      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        foreach (string word in GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
          yield return new LiteralDefinition(position++, word);
        }
      }

      foreach (LiteralDefinition literal in Segments.OfType<LiteralDefinition>())
      {
        yield return new LiteralDefinition(position++, literal.Value);
      }
    }
  }

  public IEnumerable<SegmentDefinition> PositionalMatchSegments
  {
    get
    {
      int position = 0;

      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        foreach (string word in GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
          yield return new LiteralDefinition(position++, word);
        }
      }

      foreach (SegmentDefinition segment in Segments)
      {
        switch (segment)
        {
          case LiteralDefinition literal:
            yield return new LiteralDefinition(position++, literal.Value);
            break;
          case EndOfOptionsSeparatorDefinition:
            yield return new EndOfOptionsSeparatorDefinition(position++);
            break;
        }
      }
    }
  }

  public IEnumerable<ParameterDefinition> Parameters =>
    Segments.OfType<ParameterDefinition>();

  public IEnumerable<OptionDefinition> Options =>
    Segments.OfType<OptionDefinition>();

  public bool HasRequiredParameters =>
    Parameters.Any(p => !p.IsOptional);

  public bool HasOptions => Options.Any();

  public bool HasCatchAll =>
    Parameters.Any(p => p.IsCatchAll);

  public bool HasRawCatchAll =>
    Parameters.Any(p => p.IsRaw);

  public bool HasOptionalPositionalParams =>
    Parameters.Any(p => p.IsOptional && !p.IsCatchAll);

  public bool HasEndOfOptions =>
    Segments.OfType<EndOfOptionsSeparatorDefinition>().Any();

  public IEnumerable<string> ImplementedInterfaces =>
    Implements.IsDefaultOrEmpty
      ? []
      : Implements.Select(i => i.FullInterfaceTypeName);

  public bool HasImplements => !Implements.IsDefaultOrEmpty && Implements.Length > 0;

  public bool HasExamples => !Examples.IsDefaultOrEmpty && Examples.Length > 0;
}
