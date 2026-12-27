#region Purpose
// Fluent builder for assembling RouteDefinition from pieces.
#endregion

#region Design
// The builder collects data from different analysis phases:
// - Pattern parsing -> segments
// - Fluent chain analysis -> description, aliases
// - Delegate analysis -> handler definition
// - Middleware analysis -> pipeline definition
// - Route registration context -> group prefix, order
// - Build() rebinds handler parameters to the route segments: the handler extractor marks every parameter as
//   BindingSource.Parameter, so flags, options and catch-all need rebinding from the actual segments.
// - Service and cancellation-token bindings are kept as they are during rebinding.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class RouteDefinitionBuilder
{
  private string? Pattern;
  private ImmutableArray<SegmentDefinition> Segments = [];
  private string MessageType = "Unspecified";
  private string? Description;
  private HandlerDefinition? HandlerDefinition;
  private PipelineDefinition? PipelineDefinition;
  private ImmutableArray<string> Aliases = [];
  private string? GroupPrefix;
  private int Order;
  private ImmutableArray<InterfaceImplementationDefinition> Implements = [];
  private ImmutableArray<ExampleDefinition> Examples = [];
  private bool LocalOnly;
  private bool Exclusive;

  public RouteDefinitionBuilder WithPattern(string pattern)
  {
    Pattern = pattern;
    return this;
  }

  public RouteDefinitionBuilder WithSegments(ImmutableArray<SegmentDefinition> segments)
  {
    Segments = segments;
    return this;
  }

  public RouteDefinitionBuilder WithMessageType(string messageType)
  {
    MessageType = messageType;
    return this;
  }

  public RouteDefinitionBuilder WithDescription(string? description)
  {
    Description = description;
    return this;
  }

  public RouteDefinitionBuilder WithHandler(HandlerDefinition handlerDefinition)
  {
    HandlerDefinition = handlerDefinition;
    return this;
  }

  public RouteDefinitionBuilder WithPipeline(PipelineDefinition? pipelineDefinition)
  {
    PipelineDefinition = pipelineDefinition;
    return this;
  }

  public RouteDefinitionBuilder WithAliases(ImmutableArray<string> aliases)
  {
    Aliases = aliases;
    return this;
  }

  public RouteDefinitionBuilder WithAlias(string alias)
  {
    Aliases = Aliases.Add(alias);
    return this;
  }

  public RouteDefinitionBuilder WithGroupPrefix(string? prefix)
  {
    GroupPrefix = prefix;
    return this;
  }

  public RouteDefinitionBuilder WithOrder(int order)
  {
    Order = order;
    return this;
  }

  public RouteDefinitionBuilder WithImplements(InterfaceImplementationDefinition interfaceImplementationDefinition)
  {
    Implements = Implements.Add(interfaceImplementationDefinition);
    return this;
  }

  public RouteDefinitionBuilder WithImplements(ImmutableArray<InterfaceImplementationDefinition> implementations)
  {
    Implements = implementations;
    return this;
  }

  public RouteDefinitionBuilder WithExample(ExampleDefinition exampleDefinition)
  {
    Examples = Examples.Add(exampleDefinition);
    return this;
  }

  public RouteDefinitionBuilder AsLocalOnly()
  {
    LocalOnly = true;
    return this;
  }

  public RouteDefinitionBuilder AsExclusive()
  {
    Exclusive = true;
    return this;
  }

  public RouteDefinition Build()
  {
    if (Pattern is null)
    {
      throw new InvalidOperationException("Pattern is required. Call WithPattern() before Build().");
    }

    if (HandlerDefinition is null)
    {
      throw new InvalidOperationException("Handler is required. Call WithHandler() before Build().");
    }

    HandlerDefinition reboundHandlerDefinition = RebindHandlerParameters(HandlerDefinition, Segments);

    return new RouteDefinition
    (
      OriginalPattern: Pattern,
      SegmentsEquatableArray: ApplyOptionDefaults(Segments, reboundHandlerDefinition),
      MessageType: MessageType,
      Description: Description,
      HandlerDefinition: reboundHandlerDefinition,
      PipelineDefinition: PipelineDefinition,
      AliasesEquatableArray: Aliases,
      GroupPrefix: GroupPrefix,
      Order: Order,
      ImplementsEquatableArray: Implements,
      ExamplesEquatableArray: Examples,
      IsLocalOnly: LocalOnly,
      IsExclusive: Exclusive
    );
  }

  private static ImmutableArray<SegmentDefinition> ApplyOptionDefaults(ImmutableArray<SegmentDefinition> segments, HandlerDefinition handlerDefinition)
  {
    foreach (ParameterBinding parameterBinding in handlerDefinition.ParametersEquatableArray)
    {
      if (parameterBinding.BindingSource is not (BindingSource.Option or BindingSource.Flag)
          || parameterBinding.DefaultValueExpression is not { } literal)
      {
        continue;
      }

      for (int i = 0; i < segments.Length; i++)
      {
        if (segments[i] is OptionDefinition optionDefinition && (optionDefinition.LongForm ?? optionDefinition.ShortForm) == parameterBinding.SourceName)
        {
          segments = segments.SetItem(i, optionDefinition with { DefaultValueLiteral = literal });
          break;
        }
      }
    }

    return segments;
  }

  private static HandlerDefinition RebindHandlerParameters(HandlerDefinition handlerDefinition, ImmutableArray<SegmentDefinition> segments)
  {
    List<ParameterBinding> finalParams = [];

    foreach (ParameterBinding originalParameterBinding in handlerDefinition.ParametersEquatableArray)
    {
      if (!originalParameterBinding.IsFromRoute)
      {
        finalParams.Add(originalParameterBinding);
        continue;
      }

      ParameterBinding? reboundParameterBinding = PatternStringExtractor.TryBindParameter(segments, originalParameterBinding);
      if (reboundParameterBinding is null)
      {
        string segmentNames = string.Join(", ", segments.Select(segmentDefinition => segmentDefinition switch
        {
          OptionDefinition optionDefinition => $"--{optionDefinition.LongForm ?? optionDefinition.ShortForm}",
          ParameterDefinition parameterDefinition => $"{{{parameterDefinition.Name}}}",
          LiteralDefinition literalDefinition => literalDefinition.Value,
          _ => segmentDefinition.ToString() ?? "?"
        }));
        throw new HandlerParameterMismatchException(
          originalParameterBinding.ParameterName,
          originalParameterBinding.ParameterTypeName,
          segmentNames);
      }

      finalParams.Add(originalParameterBinding.DefaultValueExpression is { } literal
        ? reboundParameterBinding with { DefaultValueExpression = literal }
        : reboundParameterBinding);
    }

    return handlerDefinition with { ParametersEquatableArray = [.. finalParams] };
  }
}
