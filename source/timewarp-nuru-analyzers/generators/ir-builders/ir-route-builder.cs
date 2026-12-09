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
// - Implements IIrRouteBuilder for polymorphic dispatch in interpreter
// - Done() registers a route at most once, even if both Done() and Build() complete it.
// - Done() on a route whose pattern failed to parse registers nothing: the interpreter already reported a
//   diagnostic, and emitting it would register a bogus route.
// - The segments passed in include prefix segments; the pattern itself excludes the group prefix.
// - Specificity is calculated from the segments.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed class IrRouteBuilder<TParent> : IIrRouteBuilder
{
  private readonly TParent Parent;
  private readonly Action<RouteDefinition> RegisterRoute;
  private readonly RouteDefinitionBuilder Builder = new();
  private readonly bool IsValid;
  private bool IsRegistered;

  internal IrRouteBuilder(
    TParent parent,
    string pattern,
    ImmutableArray<SegmentDefinition> segments,
    Action<RouteDefinition> registerRoute,
    string? groupPrefix = null,
    bool isValid = true)
  {
    Parent = parent;
    RegisterRoute = registerRoute;
    IsValid = isValid;

    Builder.WithPattern(pattern);
    Builder.WithSegments(segments);

    if (groupPrefix is not null)
    {
      Builder.WithGroupPrefix(groupPrefix);
    }

    int specificity = segments.Sum(s => s.SpecificityContribution);
    Builder.WithSpecificity(specificity);
  }

  public IrRouteBuilder<TParent> WithHandler(HandlerDefinition handler)
  {
    Builder.WithHandler(handler);
    return this;
  }

  public IrRouteBuilder<TParent> WithDescription(string description)
  {
    Builder.WithDescription(description);
    return this;
  }

  public IrRouteBuilder<TParent> WithAlias(string alias)
  {
    Builder.WithAlias(alias);
    return this;
  }

  public IrRouteBuilder<TParent> AsQuery()
  {
    Builder.WithMessageType("Query");
    return this;
  }

  public IrRouteBuilder<TParent> AsCommand()
  {
    Builder.WithMessageType("Command");
    return this;
  }

  public IrRouteBuilder<TParent> AsIdempotentCommand()
  {
    Builder.WithMessageType("IdempotentCommand");
    return this;
  }

  public IrRouteBuilder<TParent> LocalOnly()
  {
    Builder.AsLocalOnly();
    return this;
  }

  public IrRouteBuilder<TParent> Exclusive()
  {
    Builder.AsExclusive();
    return this;
  }

  public IrRouteBuilder<TParent> AddImplementation(InterfaceImplementationDefinition implementation)
  {
    Builder.WithImplements(implementation);
    return this;
  }

  public IrRouteBuilder<TParent> WithExample(string command, string? description)
  {
    Builder.WithExample(new ExampleDefinition(command, description));
    return this;
  }

  public TParent Done()
  {
    if (IsValid && !IsRegistered)
    {
      RouteDefinition route = Builder.Build();
      RegisterRoute(route);
      IsRegistered = true;
    }

    return Parent;
  }

  IIrRouteBuilder IIrRouteBuilder.WithHandler(HandlerDefinition handler) => WithHandler(handler);
  IIrRouteBuilder IIrRouteBuilder.WithDescription(string description) => WithDescription(description);
  IIrRouteBuilder IIrRouteBuilder.WithAlias(string alias) => WithAlias(alias);
  IIrRouteBuilder IIrRouteBuilder.AsQuery() => AsQuery();
  IIrRouteBuilder IIrRouteBuilder.AsCommand() => AsCommand();
  IIrRouteBuilder IIrRouteBuilder.AsIdempotentCommand() => AsIdempotentCommand();
  IIrRouteBuilder IIrRouteBuilder.LocalOnly() => LocalOnly();
  IIrRouteBuilder IIrRouteBuilder.Exclusive() => Exclusive();
  IIrRouteBuilder IIrRouteBuilder.AddImplementation(InterfaceImplementationDefinition implementation) => AddImplementation(implementation);
  IIrRouteBuilder IIrRouteBuilder.WithExample(string command, string? description) => WithExample(command, description);
  object IIrRouteBuilder.Done() => Done()!;
  object IIrRouteBuilder.DoneParent => Parent!;
}
