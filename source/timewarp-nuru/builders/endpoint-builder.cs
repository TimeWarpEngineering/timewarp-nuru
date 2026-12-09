#region Purpose
// Fluent configuration surface returned after registering a route (description, handler, metadata).
#endregion

#region Design
// Every configuration method is a no-op stub. NuruGenerator reads the call chain syntactically
// and semantically at compile time (handler, description, examples, alias, message type, LocalOnly,
// Exclusive, Implements<T>), so no route table is built at runtime; that keeps routing AOT-safe.
// Arguments such as the handler delegate and the Implements<T> configure lambda are inspected,
// never invoked.
// TBuilder lets derived builders keep their own type through the chain. Done(), the implicit
// conversion to TBuilder, and the forwarded Map and Build members let a chain continue with the
// next route or finish without an explicit Done().
// The constructor is internal so that only a builder's Map call can create an endpoint builder.
// - AsQuery / AsCommand / AsIdempotentCommand: tell AI agents how to treat the route. Query (list,
//   get, status) runs without confirmation and retries safely; Command (create, send, delete) is the
//   default, needs confirmation and no auto-retry; IdempotentCommand (set, enable, upsert) retries
//   safely.
// - Implements<T>: the generator reads property assignments from the lambda syntax and emits a
//   command class implementing the interface with those values baked in; chain several calls for
//   several interfaces.
// - Build(): equivalent to Done().Build(); the generator registers the route as Done() would.
// - Builder: alternative to Done() for reaching app-builder extension methods; Done() is preferred.
#endregion

namespace TimeWarp.Nuru;

public class EndpointBuilder<TBuilder>
  where TBuilder : NuruAppBuilder
{
  private readonly TBuilder ParentBuilder;

  internal EndpointBuilder(TBuilder builder)
  {
    ParentBuilder = builder;
  }

  public TBuilder Done() => ParentBuilder;

  public EndpointBuilder<TBuilder> WithHandler(Delegate handlerDelegate)
  {
    _ = handlerDelegate;
    return this;
  }

  public EndpointBuilder<TBuilder> WithDescription(string description)
  {
    _ = description;
    return this;
  }

  public EndpointBuilder<TBuilder> WithAlias(string alias)
  {
    _ = alias;
    return this;
  }

  public EndpointBuilder<TBuilder> WithExample(string command, string? description = null)
  {
    _ = command;
    _ = description;
    return this;
  }

  public EndpointBuilder<TBuilder> AsQuery()
  {
    return this;
  }

  public EndpointBuilder<TBuilder> AsCommand()
  {
    return this;
  }

  public EndpointBuilder<TBuilder> AsIdempotentCommand()
  {
    return this;
  }

  public EndpointBuilder<TBuilder> LocalOnly()
  {
    return this;
  }

  public EndpointBuilder<TBuilder> Exclusive()
  {
    return this;
  }

  public EndpointBuilder<TBuilder> Implements<TFilter>(Action<TFilter> configure) where TFilter : class
  {
    _ = configure;
    return this;
  }

  public EndpointBuilder<NuruAppBuilder> Map(string pattern) =>
    ParentBuilder.Map(pattern);

  public EndpointBuilder<NuruAppBuilder> Map(
    Func<NestedCompiledRouteBuilder<EndpointBuilder<NuruAppBuilder>>, EndpointBuilder<NuruAppBuilder>> configureRoute) =>
    ParentBuilder.Map(configureRoute);

  public NuruApp Build() => ParentBuilder.Build();

  public TBuilder Builder => ParentBuilder;

#pragma warning disable CA2225, CA1062 // Implicit conversion provides better fluent API ergonomics
  public static implicit operator TBuilder(EndpointBuilder<TBuilder> endpointBuilder) => endpointBuilder.ParentBuilder;
#pragma warning restore CA2225, CA1062
}

public sealed class EndpointBuilder : EndpointBuilder<NuruAppBuilder>
{
  internal EndpointBuilder(NuruAppBuilder nuruAppBuilder) : base(nuruAppBuilder)
  {
  }
}
