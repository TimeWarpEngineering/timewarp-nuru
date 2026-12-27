#region Purpose
// Lease types that run generator-emitted scope cleanup when a command method returns.
#endregion

#region Design
// Leases exist so generated code can use one `await using` per command and stay correct whatever
// the entry path: single CLI run, REPL command, REPL host call, or isolated daemon/MCP call.
// The lease types are public because the generator emits calls to them into the consumer's
// assembly; they are not meant for hand-written code.
// Runtime DI owns all disposables in the scope created for a REPL command or isolated call.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruAsyncLease : IAsyncDisposable
{
  private readonly Func<ValueTask>? DisposeAction;

  private NuruAsyncLease(Func<ValueTask>? disposeAction)
  {
    DisposeAction = disposeAction;
  }

  public static NuruAsyncLease For(Func<ValueTask> end)
  {
    ArgumentNullException.ThrowIfNull(end);
    return new NuruAsyncLease(end);
  }

  public static NuruAsyncLease Idle() => new(null);

  public ValueTask DisposeAsync()
  {
    Func<ValueTask>? disposeAction = DisposeAction;
    return disposeAction is null ? ValueTask.CompletedTask : disposeAction();
  }
}

public sealed class NuruCommandLease : IAsyncDisposable
{
  private readonly IServiceScope? ServiceScope;
  private readonly Action<IServiceScope?> SetScope;

  private NuruCommandLease(IServiceScope? serviceScope, Action<IServiceScope?> setScope)
  {
    ServiceScope = serviceScope;
    SetScope = setScope;
  }

  public static NuruCommandLease Enter
  (
    IServiceProvider rootServiceProvider,
    bool createScope,
    Action<IServiceScope?> setScope
  )
  {
    ArgumentNullException.ThrowIfNull(rootServiceProvider);
    ArgumentNullException.ThrowIfNull(setScope);

    IServiceScope? serviceScope = createScope ? rootServiceProvider.CreateScope() : null;
    setScope(serviceScope);
    return new NuruCommandLease(serviceScope, setScope);
  }

  public async ValueTask DisposeAsync()
  {
    if (ServiceScope is null)
      return;

    SetScope(null);
    if (ServiceScope is IAsyncDisposable scopeAsyncDisposable)
      await scopeAsyncDisposable.DisposeAsync().ConfigureAwait(false);
    else
      ServiceScope.Dispose();
  }
}
