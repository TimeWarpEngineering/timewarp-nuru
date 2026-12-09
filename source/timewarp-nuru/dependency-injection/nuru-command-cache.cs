#region Purpose
// Holds AddCommandScoped instances for the command currently executing and disposes them when it ends.
#endregion

#region Design
// Command scope is a cache, not an IServiceScope: the generator resolves services itself and
// calls Begin/EndAsync around each command (via NuruCommandLease), so AddCommandScoped works in
// a single CLI run where Microsoft DI has no per-command scope.
// A NuruCallContext (daemon or MCP host call) swaps in per-call state, so concurrent calls never
// share instances; otherwise one shared state serves the process.
// EndAsync takes disposeInstances because in the REPL the command's IServiceScope owns disposal
// (it captured the instances as transients), while a single CLI run owns it here.
// Instances are built through NuruConstructionProvider, which forwards session-scoped services to
// the session root and everything else to the command's provider.
// - Begin throws if a command scope is already active; GetOrCreate throws if none is active.
//   Dispose is a synchronous fallback that disposes in reverse creation order; DisposeAsync delegates
//   to EndAsync(disposeInstances: true).
// - GetOrCreate calls the factory at most once per service type for the command.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruCommandCache : IDisposable, IAsyncDisposable
{
  private readonly CommandState SharedCommandState = new();

  private CommandState CurrentCommandState => NuruCallContext.CurrentNuruCallContext?.GetState(this, static () => new CommandState()) ?? SharedCommandState;

  private Dictionary<Type, object>? Instances { get => CurrentCommandState.Instances; set => CurrentCommandState.Instances = value; }

  private List<object>? CreationOrder { get => CurrentCommandState.CreationOrder; set => CurrentCommandState.CreationOrder = value; }

  public void Begin()
  {
    if (Instances is not null)
      throw new InvalidOperationException("A Nuru command scope is already active.");

    Instances = [];
    CreationOrder = [];
  }

  public TService GetOrCreate<TService>
  (
    Type serviceType,
    IServiceProvider serviceProvider,
    Func<IServiceProvider, TService> factory
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(serviceProvider);
    ArgumentNullException.ThrowIfNull(factory);

    if (Instances is null || CreationOrder is null)
      throw new InvalidOperationException("Nuru command scope is not active.");

    if (Instances.TryGetValue(serviceType, out object? existing))
      return (TService)existing;

    NuruSessionCache? nuruSessionCache = serviceProvider.GetService<NuruSessionCache>();
    IServiceProvider constructionServiceProvider = nuruSessionCache is null
      ? serviceProvider
      : new NuruConstructionProvider(nuruSessionCache.RootServiceProvider, serviceProvider);
    TService created = factory(constructionServiceProvider);
    Instances.Add(serviceType, created);
    CreationOrder.Add(created);
    return created;
  }

  public async ValueTask EndAsync(bool disposeInstances)
  {
    if (CreationOrder is null)
      return;

    object[] pending = [.. CreationOrder];
    CreationOrder = null;
    Instances = null;
    if (disposeInstances)
      await NuruInstanceDisposal.DisposeReverseAsync(pending).ConfigureAwait(false);
  }

  public void Dispose()
  {
    if (CreationOrder is null)
      return;

    object[] pending = [.. CreationOrder];
    CreationOrder = null;
    Instances = null;

    for (int index = pending.Length - 1; index >= 0; index--)
    {
      if (pending[index] is IDisposable disposable)
        disposable.Dispose();
    }
  }

  public ValueTask DisposeAsync() => EndAsync(disposeInstances: true);

  private sealed class CommandState
  {
    public Dictionary<Type, object>? Instances;
    public List<object>? CreationOrder;
  }
}
