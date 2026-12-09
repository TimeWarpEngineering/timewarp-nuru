#region Purpose
// Pipeline behavior interfaces for cross-cutting concerns that wrap handler execution.
#endregion

#region Design
// Behaviors are instantiated once (singleton) with services through constructor injection, and give
// full control of execution flow: before/after logic, exception handling and retry, short-circuiting
// (authorization), and resource scopes such as using statements.
// - INuruBehavior.HandleAsync: call proceed exactly once to continue the pipeline, or not at all to
//   short-circuit. Behaviors run in registration order; first registered is outermost.
// - INuruBehavior<TFilter>: applies only to commands implementing TFilter and is skipped for the rest.
//   The generator decides at compile time which routes include it, so non-matching routes pay no
//   runtime cost. A behavior may implement only one INuruBehavior<TFilter>; implementing several is a
//   compile-time error. The TFilter instance comes from a delegate route's .Implements<T>() or from an
//   endpoint class that implements the interface.
#endregion

namespace TimeWarp.Nuru;

public interface INuruBehavior
{
  ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed);
}

public interface INuruBehavior<TFilter> where TFilter : class
{
  ValueTask HandleAsync(BehaviorContext<TFilter> behaviorContext, Func<ValueTask> proceed);
}
