#region Purpose
// Holds AddSessionScoped instances for a REPL session or one CLI invocation and disposes them on reset.
#endregion

#region Design
// Session scope is a cache held by a singleton, not an IServiceScope; services are registered as
// transients that delegate here so instances live from first resolution until ResetAsync.
// Root is the construction provider, which keeps session services from capturing instances that
// belong to a shorter-lived scope.
// Per-call state: inside a NuruCallContext each call gets its own SessionState, so daemon/MCP
// calls never share session instances; outside one a single shared state is used.
// ResetAsync disposes in reverse creation order and never touches process-wide singletons.
// - GetOrCreate calls the factory at most once per session and service type. Tracks lets the command
//   lease recognize session instances so a command scope does not dispose them.
// - Dispose is a synchronous fallback in reverse creation order; DisposeAsync is ResetAsync.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruSessionCache : IDisposable, IAsyncDisposable
{
  private readonly SessionState SharedSessionState = new();

  private SessionState CurrentSessionState => NuruCallContext.CurrentNuruCallContext?.GetState(this, static () => new SessionState()) ?? SharedSessionState;

  private Dictionary<Type, object> Instances => CurrentSessionState.Instances;

  private List<object> CreationOrder => CurrentSessionState.CreationOrder;

  public NuruSessionCache(IServiceProvider rootServiceProvider)
  {
    ArgumentNullException.ThrowIfNull(rootServiceProvider);
    RootServiceProvider = rootServiceProvider;
  }

  public IServiceProvider RootServiceProvider { get; }

  public TService GetOrCreate<TService>(Type serviceType, Func<TService> factory)
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(factory);

    if (Instances.TryGetValue(serviceType, out object? existing))
      return (TService)existing;

    TService created = factory();
    Instances.Add(serviceType, created);
    CreationOrder.Add(created);
    return created;
  }

  internal bool Tracks(object instance)
  {
    ArgumentNullException.ThrowIfNull(instance);

    foreach (object existing in Instances.Values)
    {
      if (ReferenceEquals(existing, instance))
        return true;
    }

    return false;
  }

  public async ValueTask ResetAsync()
  {
    object[] pending = [.. CreationOrder];
    CreationOrder.Clear();
    Instances.Clear();
    await NuruInstanceDisposal.DisposeReverseAsync(pending).ConfigureAwait(false);
  }

  public void Dispose()
  {
    object[] pending = [.. CreationOrder];
    CreationOrder.Clear();
    Instances.Clear();

    for (int index = pending.Length - 1; index >= 0; index--)
    {
      if (pending[index] is IDisposable disposable)
        disposable.Dispose();
    }
  }

  public ValueTask DisposeAsync() => ResetAsync();

  private sealed class SessionState
  {
    public readonly Dictionary<Type, object> Instances = [];
    public readonly List<object> CreationOrder = [];
  }
}
