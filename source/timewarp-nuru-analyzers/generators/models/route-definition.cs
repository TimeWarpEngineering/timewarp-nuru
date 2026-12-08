#region Purpose
// Compile-time model of a complete route definition, consumed only by the source generator.
#endregion

namespace TimeWarp.Nuru.Generators;

/// <summary>
/// Design-time representation of a complete route definition.
/// This type exists only during compilation for use by the source generator.
/// </summary>
/// <param name="OriginalPattern">The original route pattern string as written in code</param>
/// <param name="Segments">The parsed segments of the route</param>
/// <param name="MessageType">The inferred message type (Query, Command, IdempotentCommand, Unspecified)</param>
/// <param name="Description">Optional description for help text</param>
/// <param name="Handler">Information about the handler method</param>
/// <param name="Pipeline">Optional middleware pipeline configuration</param>
/// <param name="Aliases">Alternative patterns that map to the same handler</param>
/// <param name="GroupPrefix">Prefix inherited from route group, if any</param>
/// <param name="ComputedSpecificity">Calculated specificity for route matching priority</param>
/// <param name="Order">Explicit order override, if specified</param>
/// <param name="Implements">
/// Interface implementations declared via <c>.Implements&lt;T&gt;()</c>.
/// Used for delegate routes to declare filter interfaces for behaviors.
/// </param>
/// <param name="GroupTypeHierarchy">Type hierarchy for group filtering in subset CLI editions</param>
/// <param name="Examples">
/// Usage examples declared via <c>[NuruRouteExample]</c> or <c>.WithExample()</c>, in declaration order.
/// </param>
  /// <param name="Destructive">
  /// The endpoint class's <c>TimeWarp.Contracts.DestructiveAttribute</c> value: true, false for
  /// <c>[Destructive(false)]</c>, null without it.
  /// </param>
/// <param name="IsLocalOnly">
/// True when the route carries <c>[LocalOnly]</c> or <c>.LocalOnly()</c>: a served app never forwards it.
/// </param>
/// <param name="IsExclusive">
/// True when the route carries <c>[Exclusive]</c> or <c>.Exclusive()</c>: its calls take the app's exclusive gate.
/// </param>
/// <param name="GroupPath">
/// Metadata-only group segments from <c>[Operation(Group = ...)]</c>. Not part of the route pattern.
/// Empty when the group comes from <see cref="GroupPrefix"/> or the route is ungrouped.
/// </param>
  /// <param name="OpenWorld">The endpoint class's <c>TimeWarp.Contracts.OpenWorldAttribute</c> value, or null without it.</param>
  /// <param name="Title">
  /// An operation's <c>OperationAttribute.Title</c>, or a route class's <c>[DisplayName]</c> when it has no
  /// operation. Null when unset or blank.
  /// </param>
/// <param name="GroupDescriptions">
/// Descriptions from <c>[NuruRouteGroup(Description = ...)]</c> on the route's group classes, each keyed by
/// that group's full prefix, root to leaf. Empty when no group sets one.
/// </param>
/// <param name="IsExplicitOnly">
/// True for a referenced-assembly endpoint found only through <c>Map&lt;T&gt;()</c>. Only an app
/// that maps it gets it; <c>DiscoverEndpoints()</c> does not.
/// </param>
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
  /// <summary>
  /// Creates a RouteDefinition with default values for optional parameters.
  /// </summary>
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

  /// <summary>
  /// Gets the catalog <c>groupPath</c>: <see cref="GroupPath"/> when set, otherwise the
  /// <see cref="GroupPrefix"/> words.
  /// </summary>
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

  /// <summary>
  /// Gets the description of the group whose full prefix is <paramref name="prefix"/>, or null when unset.
  /// </summary>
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

  /// <summary>
  /// Returns this route with <see cref="GroupPrefix"/> replaced by <paramref name="effectivePrefix"/>,
  /// which drops leading words of the current prefix (group filtering for a subset edition). The
  /// <see cref="GroupDescriptions"/> keys drop the same leading words, and a group whose prefix is
  /// dropped entirely loses its description.
  /// </summary>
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

  /// <summary>
  /// Gets the full pattern including group prefix.
  /// </summary>
  public string FullPattern => string.IsNullOrEmpty(GroupPrefix)
    ? OriginalPattern
    : $"{GroupPrefix} {OriginalPattern}";

  /// <summary>
  /// Gets the effective pattern reconstructed from segments.
  /// This includes all parameters and options extracted from endpoints.
  /// For fluent routes, this matches FullPattern. For endpoints,
  /// this shows the actual route structure with properties.
  /// </summary>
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

  /// <summary>
  /// Gets all literal segments in order, including group prefix literals.
  /// </summary>
  public IEnumerable<LiteralDefinition> Literals
  {
    get
    {
      int position = 0;

      // Prepend group prefix as literal(s) if present
      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        foreach (string word in GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
          yield return new LiteralDefinition(position++, word);
        }
      }

      // Then yield original literals from segments (with adjusted positions)
      foreach (LiteralDefinition literal in Segments.OfType<LiteralDefinition>())
      {
        yield return new LiteralDefinition(position++, literal.Value);
      }
    }
  }

  /// <summary>
  /// Gets all segments that require positional matching, in order.
  /// This includes group prefix literals, pattern literals, and end-of-options separators.
  /// Used by the route matcher emitter to generate positional matching code.
  /// </summary>
  public IEnumerable<SegmentDefinition> PositionalMatchSegments
  {
    get
    {
      int position = 0;

      // Prepend group prefix as literal(s) if present
      if (!string.IsNullOrEmpty(GroupPrefix))
      {
        foreach (string word in GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
          yield return new LiteralDefinition(position++, word);
        }
      }

      // Then yield literals and end-of-options from segments (with adjusted positions)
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

  /// <summary>
  /// Gets all parameter segments in order.
  /// </summary>
  public IEnumerable<ParameterDefinition> Parameters =>
    Segments.OfType<ParameterDefinition>();

  /// <summary>
  /// Gets all option segments in order.
  /// </summary>
  public IEnumerable<OptionDefinition> Options =>
    Segments.OfType<OptionDefinition>();

  /// <summary>
  /// Gets whether this route has any required parameters.
  /// </summary>
  public bool HasRequiredParameters =>
    Parameters.Any(p => !p.IsOptional);

  /// <summary>
  /// Gets whether this route has any options.
  /// </summary>
  public bool HasOptions => Options.Any();

  /// <summary>
  /// Gets whether this route has a catch-all parameter.
  /// </summary>
  public bool HasCatchAll =>
    Parameters.Any(p => p.IsCatchAll);

  /// <summary>
  /// Gets whether this route has a raw catch-all ({**name}).
  /// The handler receives every remaining token, including option-shaped tokens.
  /// </summary>
  public bool HasRawCatchAll =>
    Parameters.Any(p => p.IsRaw);

  /// <summary>
  /// Gets whether this route has any optional positional parameters.
  /// </summary>
  public bool HasOptionalPositionalParams =>
    Parameters.Any(p => p.IsOptional && !p.IsCatchAll);

  /// <summary>
  /// Gets whether this route explicitly includes the end-of-options separator (--).
  /// When true, the -- must be present in the input and matched as part of the route.
  /// </summary>
  public bool HasEndOfOptions =>
    Segments.OfType<EndOfOptionsSeparatorDefinition>().Any();

  /// <summary>
  /// Gets the interface type names this route's command implements.
  /// Combines interfaces from <c>.Implements&lt;T&gt;()</c> calls (delegate routes)
  /// and from the command class itself (endpoints).
  /// </summary>
  public IEnumerable<string> ImplementedInterfaces =>
    Implements.IsDefaultOrEmpty
      ? []
      : Implements.Select(i => i.FullInterfaceTypeName);

  /// <summary>
  /// Gets whether this route has any interface implementations.
  /// </summary>
  public bool HasImplements => !Implements.IsDefaultOrEmpty && Implements.Length > 0;

  /// <summary>
  /// Gets whether this route has any usage examples.
  /// </summary>
  public bool HasExamples => !Examples.IsDefaultOrEmpty && Examples.Length > 0;
}
