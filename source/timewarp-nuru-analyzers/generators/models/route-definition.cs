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
// - `ImplementsEquatableArray` declares filter interfaces for delegate routes (`.Implements<T>()`); for endpoints the
//   command class's own interfaces are used.
// - `Destructive` and `OpenWorld` are the endpoint class's `TimeWarp.Contracts` attribute values; null means
//   the attribute is absent (`Destructive` can also be an explicit false).
// - `IsLocalOnly` means a served app never forwards the route; `IsExclusive` means its calls take the app's
//   exclusive gate.
// - `GroupPathEquatableArray` holds metadata-only group segments from `[Operation(Group = ...)]` and is not part of the
//   pattern; `CatalogGroupPath` uses it when set, otherwise the `GroupPrefix` words.
// - `Title` is the operation's title or the route class's `[DisplayName]`; null when unset or blank.
// - `GroupDescriptionsEquatableArray` are keyed by each group's full prefix, root to leaf; `FindGroupDescription` compares
//   ignoring case.
// - `WithStrippedGroupPrefix` drops leading prefix words for subset CLI editions; `GroupDescriptionsEquatableArray` keys
//   drop the same words and a group whose prefix is dropped entirely loses its description.
// - `IsExplicitOnly` marks a referenced-assembly endpoint found only through `Map<T>()`;
//   `DiscoverEndpoints()` skips it.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record RouteDefinition(
  string OriginalPattern,
  EquatableArray<SegmentDefinition> SegmentsEquatableArray,
  string MessageType,
  string? Description,
  HandlerDefinition HandlerDefinition,
  PipelineDefinition? PipelineDefinition,
  EquatableArray<string> AliasesEquatableArray,
  string? GroupPrefix,
  int Order,
  EquatableArray<InterfaceImplementationDefinition> ImplementsEquatableArray = default,
  EquatableArray<string> GroupTypeHierarchyEquatableArray = default,
  EquatableArray<ExampleDefinition> ExamplesEquatableArray = default,
  bool? Destructive = null,
  bool IsLocalOnly = false,
  EquatableArray<string> GroupPathEquatableArray = default,
  bool IsExclusive = false,
  bool? OpenWorld = null,
  string? Title = null,
  bool IsExplicitOnly = false,
  EquatableArray<GroupDescriptionDefinition> GroupDescriptionsEquatableArray = default,
  string? Details = null)
{
  public static RouteDefinition Create(
    string originalPattern,
    EquatableArray<SegmentDefinition> segmentsEquatableArray,
    HandlerDefinition handlerDefinition,
    string messageType = "Unspecified",
    string? description = null,
    PipelineDefinition? pipelineDefinition = null,
    EquatableArray<string>? aliasesEquatableArray = null,
    string? groupPrefix = null,
    int order = 0,
    EquatableArray<InterfaceImplementationDefinition>? implementsEquatableArray = null,
    EquatableArray<string>? groupTypeHierarchyEquatableArray = null,
    EquatableArray<ExampleDefinition>? examplesEquatableArray = null,
    bool? destructive = null,
    bool isLocalOnly = false,
    EquatableArray<string>? groupPathEquatableArray = null,
    bool isExclusive = false,
    bool? openWorld = null,
    string? title = null,
    EquatableArray<GroupDescriptionDefinition>? groupDescriptionsEquatableArray = null,
    string? details = null)
  {
    return new RouteDefinition(
      OriginalPattern: originalPattern,
      SegmentsEquatableArray: segmentsEquatableArray,
      MessageType: messageType,
      Description: description,
      Details: details,
      HandlerDefinition: handlerDefinition,
      PipelineDefinition: pipelineDefinition,
      AliasesEquatableArray: aliasesEquatableArray ?? [],
      GroupPrefix: groupPrefix,
      Order: order,
      ImplementsEquatableArray: implementsEquatableArray ?? [],
      GroupTypeHierarchyEquatableArray: groupTypeHierarchyEquatableArray ?? [],
      ExamplesEquatableArray: examplesEquatableArray ?? [],
      Destructive: destructive,
      IsLocalOnly: isLocalOnly,
      GroupPathEquatableArray: groupPathEquatableArray ?? [],
      IsExclusive: isExclusive,
      OpenWorld: openWorld,
      Title: title,
      GroupDescriptionsEquatableArray: groupDescriptionsEquatableArray ?? []);
  }

  public IReadOnlyList<string> CatalogGroupPath
  {
    get
    {
      if (!GroupPathEquatableArray.IsDefaultOrEmpty)
        return GroupPathEquatableArray;

      return string.IsNullOrEmpty(GroupPrefix)
        ? []
        : GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
  }

  public string? FindGroupDescription(string prefix)
  {
    if (GroupDescriptionsEquatableArray.IsDefaultOrEmpty)
      return null;

    foreach (GroupDescriptionDefinition groupDescriptionDefinition in GroupDescriptionsEquatableArray)
    {
      if (string.Equals(groupDescriptionDefinition.Prefix, prefix, StringComparison.OrdinalIgnoreCase))
        return groupDescriptionDefinition.Description;
    }

    return null;
  }

  public RouteDefinition WithStrippedGroupPrefix(string? effectivePrefix)
  {
    int removed = CountWords(GroupPrefix) - CountWords(effectivePrefix);
    if (GroupDescriptionsEquatableArray.IsDefaultOrEmpty || removed <= 0)
      return this with { GroupPrefix = effectivePrefix };

    ImmutableArray<GroupDescriptionDefinition>.Builder keptBuilder = ImmutableArray.CreateBuilder<GroupDescriptionDefinition>();
    foreach (GroupDescriptionDefinition groupDescriptionDefinition in GroupDescriptionsEquatableArray)
    {
      string[] words = groupDescriptionDefinition.Prefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (words.Length > removed)
        keptBuilder.Add(groupDescriptionDefinition with { Prefix = string.Join(" ", words[removed..]) });
    }

    return this with { GroupPrefix = effectivePrefix, GroupDescriptionsEquatableArray = keptBuilder.ToImmutable() };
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
      StringBuilder stringBuilder = new();

      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        stringBuilder.Append(GroupPrefix);
      }

      foreach (SegmentDefinition segmentDefinition in SegmentsEquatableArray)
      {
        if (stringBuilder.Length > 0)
          stringBuilder.Append(' ');

        switch (segmentDefinition)
        {
          case LiteralDefinition literalDefinition:
            stringBuilder.Append(literalDefinition.Value);
            break;
          case ParameterDefinition parameterDefinition:
            stringBuilder.Append(parameterDefinition.PatternSyntax);
            break;
          case OptionDefinition optionDefinition:
            stringBuilder.Append(optionDefinition.PatternSyntax);
            break;
          case EndOfOptionsSeparatorDefinition:
            stringBuilder.Append("--");
            break;
        }
      }

      return stringBuilder.ToString();
    }
  }

  public int ComputedSpecificity =>
    Literals.Sum(literalDefinition => literalDefinition.SpecificityContribution) +
    SegmentsEquatableArray.Where(segmentDefinition => segmentDefinition is not LiteralDefinition).Sum(segmentDefinition => segmentDefinition.SpecificityContribution);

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

      foreach (LiteralDefinition literalDefinition in SegmentsEquatableArray.OfType<LiteralDefinition>())
      {
        yield return new LiteralDefinition(position++, literalDefinition.Value);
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

      foreach (SegmentDefinition segmentDefinition in SegmentsEquatableArray)
      {
        switch (segmentDefinition)
        {
          case LiteralDefinition literalDefinition:
            yield return new LiteralDefinition(position++, literalDefinition.Value);
            break;
          case EndOfOptionsSeparatorDefinition:
            yield return new EndOfOptionsSeparatorDefinition(position++);
            break;
        }
      }
    }
  }

  public IEnumerable<ParameterDefinition> Parameters =>
    SegmentsEquatableArray.OfType<ParameterDefinition>();

  public IEnumerable<OptionDefinition> Options =>
    SegmentsEquatableArray.OfType<OptionDefinition>();

  public bool HasRequiredParameters =>
    Parameters.Any(parameterDefinition => !parameterDefinition.IsOptional);

  public bool HasOptions => Options.Any();

  public bool HasCatchAll =>
    Parameters.Any(parameterDefinition => parameterDefinition.IsCatchAll);

  public bool HasRawCatchAll =>
    Parameters.Any(parameterDefinition => parameterDefinition.IsRaw);

  public bool HasOptionalPositionalParams =>
    Parameters.Any(parameterDefinition => parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll);

  public bool HasEndOfOptions =>
    SegmentsEquatableArray.OfType<EndOfOptionsSeparatorDefinition>().Any();

  public IEnumerable<string> ImplementedInterfaces =>
    ImplementsEquatableArray.IsDefaultOrEmpty
      ? []
      : ImplementsEquatableArray.Select(interfaceImplementationDefinition => interfaceImplementationDefinition.FullInterfaceTypeName);

  public bool HasImplements => !ImplementsEquatableArray.IsDefaultOrEmpty && ImplementsEquatableArray.Length > 0;

  public bool HasExamples => !ExamplesEquatableArray.IsDefaultOrEmpty && ExamplesEquatableArray.Length > 0;
}
