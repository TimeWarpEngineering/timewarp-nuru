#region Purpose
// Base context handed to pipeline behaviors, carrying request metadata and the command instance.
#endregion

#region Design
// A new context is created for each request. CorrelationId is a fresh GUID string for correlating log
// entries across behaviors and handlers.
// - CommandName: the route pattern being executed ("ping", "greet {name}", "user add").
// - CommandTypeName: the user-defined command class name for endpoints ("DeployCommand"); a generated
//   name ("Route_0") for delegate routes.
// - Command: the user-defined command instance with bound parameters for endpoints. For delegate
//   routes it is a generated command instance; when .Implements<T>() was used, the generated class
//   implements that interface with the configured property values. Cast it to test for filter
//   interfaces such as IRequireAuthorization or IRetryable.
// - BehaviorContext<TFilter>.Command hides the base member with a TFilter-typed one, guaranteed to
//   implement TFilter, so filtered behaviors need no cast.
#endregion

namespace TimeWarp.Nuru;

public class BehaviorContext
{
  public required string CommandName { get; init; }

  public required string CommandTypeName { get; init; }

  public required CancellationToken CancellationToken { get; init; }

  public string CorrelationId { get; } = Guid.NewGuid().ToString();

  public object? Command { get; init; }
}

public class BehaviorContext<TFilter> : BehaviorContext where TFilter : class
{
  public new required TFilter Command { get; init; }
}
