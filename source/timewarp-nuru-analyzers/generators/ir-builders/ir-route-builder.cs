#region Purpose
// IR builder that mirrors the route builder DSL for semantic interpretation.
#endregion

#region Design
// This builder is used by the DslInterpreter to configure a single route,
// accumulating state via the internal RouteDefinitionBuilder.
//
// Key design:
// - Method names mirror DSL methods exactly
// - Uses existing RouteDefinitionBuilder for state accumulation
// - Done() registers the route with parent and returns parent for chaining
// - Done() registers a route at most once, even if both Done() and Build() complete it.
// - Done() on a route whose pattern failed to parse registers nothing: the interpreter already reported a
//   diagnostic, and emitting it would register a bogus route.
// - Pattern segments exclude the group prefix. RouteDefinition scores both together.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class IrRouteBuilder
{
  public IrRouteSource ParentIrRouteSource { get; }
  private readonly RouteDefinitionBuilder RouteDefinitionBuilder = new();
  private readonly bool IsValid;
  private bool IsRegistered;

  internal IrRouteBuilder(
    IrRouteSource parentIrRouteSource,
    string pattern,
    ImmutableArray<SegmentDefinition> segments,
    string? groupPrefix = null,
    bool isValid = true)
  {
    ParentIrRouteSource = parentIrRouteSource;
    IsValid = isValid;

    RouteDefinitionBuilder.WithPattern(pattern);
    RouteDefinitionBuilder.WithSegments(segments);

    if (groupPrefix is not null)
    {
      RouteDefinitionBuilder.WithGroupPrefix(groupPrefix);
    }
  }

  public IrRouteBuilder WithHandler(HandlerDefinition handlerDefinition)
  {
    RouteDefinitionBuilder.WithHandler(handlerDefinition);
    return this;
  }

  public IrRouteBuilder WithDescription(string description)
  {
    RouteDefinitionBuilder.WithDescription(description);
    return this;
  }

  public IrRouteBuilder WithAlias(string alias)
  {
    RouteDefinitionBuilder.WithAlias(alias);
    return this;
  }

  public IrRouteBuilder AsQuery()
  {
    RouteDefinitionBuilder.WithMessageType(MessageType.Query);
    return this;
  }

  public IrRouteBuilder AsCommand()
  {
    RouteDefinitionBuilder.WithMessageType(MessageType.Command);
    return this;
  }

  public IrRouteBuilder AsIdempotentCommand()
  {
    RouteDefinitionBuilder.WithMessageType(MessageType.IdempotentCommand);
    return this;
  }

  public IrRouteBuilder LocalOnly()
  {
    RouteDefinitionBuilder.AsLocalOnly();
    return this;
  }

  public IrRouteBuilder Exclusive()
  {
    RouteDefinitionBuilder.AsExclusive();
    return this;
  }

  public IrRouteBuilder AddImplementation(InterfaceImplementationDefinition interfaceImplementationDefinition)
  {
    RouteDefinitionBuilder.WithImplements(interfaceImplementationDefinition);
    return this;
  }

  public IrRouteBuilder WithExample(string command, string? description)
  {
    RouteDefinitionBuilder.WithExample(new ExampleDefinition(command, description));
    return this;
  }

  public IrRouteSource Done()
  {
    if (IsValid && !IsRegistered)
    {
      RouteDefinition routeDefinition = RouteDefinitionBuilder.Build();
      ParentIrRouteSource.RegisterRoute(routeDefinition);
      IsRegistered = true;
    }

    return ParentIrRouteSource;
  }
}
