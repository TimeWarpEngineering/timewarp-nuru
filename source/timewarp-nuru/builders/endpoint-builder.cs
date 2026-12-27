#region Purpose
// Fluent configuration surface returned after registering a route (description, handler, metadata).
#endregion

#region Design
// Every configuration method is a no-op stub. NuruGenerator reads the call chain syntactically
// and semantically at compile time (handler, description, examples, alias, message type, LocalOnly,
// Exclusive, Implements<T>), so no route table is built at runtime; that keeps routing AOT-safe.
// Arguments such as the handler delegate and the Implements<T> configure lambda are inspected,
// never invoked.
// Done() closes a route and returns its app or enclosing group. Implicit conversion to
// TBuilder does the same. Only app endpoints have Map and Build extensions, so close
// grouped routes with Done() before continuing the fluent chain on the group.
// The constructor is internal so that only a builder's Map call can create an endpoint builder.
// - AsQuery / AsCommand / AsIdempotentCommand: tell AI agents how to treat the route. Query (list,
//   get, status) runs without confirmation and retries safely; Command (create, send, delete) is the
//   default, needs confirmation and no auto-retry; IdempotentCommand (set, enable, upsert) retries
//   safely.
// - Implements<T>: the generator reads property assignments from the lambda syntax and emits a
//   command class implementing the interface with those values baked in; chain several calls for
//   several interfaces.
// - Builder: alternative to Done() for reaching app-builder extension methods; Done() is preferred.
#endregion

namespace TimeWarp.Nuru;

public sealed class EndpointBuilder<TBuilder>
  where TBuilder : class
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

  public TBuilder Builder => ParentBuilder;

#pragma warning disable CA2225, CA1062 // Implicit conversion provides better fluent API ergonomics
  public static implicit operator TBuilder(EndpointBuilder<TBuilder> endpointBuilder) => endpointBuilder.ParentBuilder;
#pragma warning restore CA2225, CA1062
}
