#region Purpose
// Marker interface for route configuration builders.
#endregion

#region Design
// Routes are configured with handler, description, message type, etc.
// and return to their parent (app or group) via Done().
// - AsQuery marks a read-only route that is safe to retry; AsCommand a state-changing, non-idempotent one;
//   AsIdempotentCommand a state-changing one that is safe to retry.
// - LocalOnly keeps the route in the CLI process, so a served app never forwards it. Exclusive runs the
//   route's calls one at a time against other exclusive calls.
// - WithExample takes the command verbatim as typed after the executable name.
// - DoneParent exposes the parent builder for error recovery: skip this route and keep the chain.
// - Done() returns the parent boxed as object for polymorphic dispatch.
#endregion

namespace TimeWarp.Nuru.Generators;

public interface IIrRouteBuilder
{
  IIrRouteBuilder WithHandler(HandlerDefinition handlerDefinition);

  IIrRouteBuilder WithDescription(string description);

  IIrRouteBuilder WithAlias(string aliasPattern);

  IIrRouteBuilder AsQuery();

  IIrRouteBuilder AsCommand();

  IIrRouteBuilder AsIdempotentCommand();

  IIrRouteBuilder LocalOnly();

  IIrRouteBuilder Exclusive();

  IIrRouteBuilder AddImplementation(InterfaceImplementationDefinition interfaceImplementationDefinition);

  IIrRouteBuilder WithExample(string command, string? description);

  object Done();

  object DoneParent { get; }
}
