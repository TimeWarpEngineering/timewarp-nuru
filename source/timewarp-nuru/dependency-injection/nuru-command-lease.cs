#region Purpose
// Lease types that run generator-emitted scope cleanup when a command method returns.
#endregion

#region Design
// Leases exist so generated code can use one `await using` per command and stay correct whatever
// the entry path: single CLI run, REPL command, REPL host call, or isolated daemon/MCP call.
// The lease types are public because the generator emits calls to them into the consumer's
// assembly; they are not meant for hand-written code.
// ReleaseSessionInstances reaches into the Microsoft scope's private _disposables list (trim
// suppressed with a justification) because session services are registered transient, which the
// command scope would otherwise dispose along with the command and end the session early.
// - Enter has four paths: an isolated call (own scope, command scope and session, session reset on
//   exit), the REPL host call (idle, owns nothing, because nested commands own the command cache and
//   an early Begin would make the first command's Begin throw), a single CLI run (no scope, resets
//   the session), and a REPL command (new IServiceScope, session kept).
// - NuruAsyncLease.Idle never disposes; For picks the REPL or single-run cleanup delegate.
// - The command scope is disposed after the command cache ends; the session reset happens last and
//   only for single-run and isolated calls.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruAsyncLease : IAsyncDisposable
{
  private readonly Func<ValueTask>? DisposeAction;

  private NuruAsyncLease(Func<ValueTask>? disposeAction)
  {
    DisposeAction = disposeAction;
  }

  public static NuruAsyncLease For(bool fromRepl, Func<ValueTask> replEnd, Func<ValueTask> singleRunEnd)
  {
    ArgumentNullException.ThrowIfNull(replEnd);
    ArgumentNullException.ThrowIfNull(singleRunEnd);
    return new NuruAsyncLease(fromRepl ? replEnd : singleRunEnd);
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
  private readonly IServiceProvider? RootServiceProvider;
  private readonly IServiceScope? ServiceScope;
  private readonly bool ResetSession;
  private readonly Action<IServiceScope?>? SetScope;

  private NuruCommandLease
  (
    IServiceProvider? rootServiceProvider,
    IServiceScope? serviceScope,
    bool resetSession,
    Action<IServiceScope?>? setScope
  )
  {
    RootServiceProvider = rootServiceProvider;
    ServiceScope = serviceScope;
    ResetSession = resetSession;
    SetScope = setScope;
  }

  public static NuruCommandLease Enter
  (
    IServiceProvider rootServiceProvider,
    bool fromRepl,
    Action<IServiceScope?> setScope,
    bool hostRepl = false,
    bool isolatedCall = false
  )
  {
    ArgumentNullException.ThrowIfNull(rootServiceProvider);
    ArgumentNullException.ThrowIfNull(setScope);

    if (isolatedCall && !fromRepl)
    {
      IServiceScope callServiceScope = rootServiceProvider.CreateScope();
      setScope(callServiceScope);
      rootServiceProvider.GetService<NuruCommandCache>()?.Begin();
      return new NuruCommandLease(rootServiceProvider, callServiceScope, resetSession: true, setScope);
    }

    if (hostRepl && !fromRepl)
    {
      setScope(null);
      return new NuruCommandLease(rootServiceProvider: null, serviceScope: null, resetSession: false, setScope);
    }

    NuruCommandCache? nuruCommandCache = rootServiceProvider.GetService<NuruCommandCache>();

    if (!fromRepl)
    {
      setScope(null);
      nuruCommandCache?.Begin();
      return new NuruCommandLease(rootServiceProvider, serviceScope: null, resetSession: true, setScope);
    }

    IServiceScope serviceScope = rootServiceProvider.CreateScope();
    setScope(serviceScope);
    nuruCommandCache?.Begin();
    return new NuruCommandLease(rootServiceProvider, serviceScope, resetSession: false, setScope);
  }

  public static async ValueTask ResetSessionAsync(IServiceProvider? rootServiceProvider)
  {
    if (rootServiceProvider is null)
      return;

    NuruSessionCache? nuruSessionCache = rootServiceProvider.GetService<NuruSessionCache>();
    if (nuruSessionCache is not null)
      await nuruSessionCache.ResetAsync().ConfigureAwait(false);
  }

  public async ValueTask DisposeAsync()
  {
    if (RootServiceProvider is null)
      return;

    NuruCommandCache? nuruCommandCache = RootServiceProvider.GetService<NuruCommandCache>();
    if (nuruCommandCache is not null)
      await nuruCommandCache.EndAsync(disposeInstances: ServiceScope is null).ConfigureAwait(false);

    if (ServiceScope is not null)
    {
      NuruSessionCache? nuruSessionCache = RootServiceProvider.GetService<NuruSessionCache>();
      if (nuruSessionCache is not null)
        ReleaseSessionInstances(ServiceScope, nuruSessionCache);

      if (ServiceScope is IAsyncDisposable scopeAsyncDisposable)
        await scopeAsyncDisposable.DisposeAsync().ConfigureAwait(false);
      else
        ServiceScope.Dispose();

      SetScope?.Invoke(null);
    }

    if (ResetSession)
      await ResetSessionAsync(RootServiceProvider).ConfigureAwait(false);
  }

  [UnconditionalSuppressMessage(
    "Trimming",
    "IL2075",
    Justification = "Microsoft.Extensions.DependencyInjection stores scope-owned disposables in a private list. Session instances are transients so a later invocation can replace them, and a command scope must not dispose them.")]
  private static void ReleaseSessionInstances(IServiceScope serviceScope, NuruSessionCache nuruSessionCache)
  {
    for (Type? type = serviceScope.GetType(); type is not null; type = type.BaseType)
    {
      FieldInfo? fieldInfo = type.GetField("_disposables", BindingFlags.Instance | BindingFlags.NonPublic);
      if (fieldInfo?.GetValue(serviceScope) is not List<object> disposables)
        continue;

      disposables.RemoveAll(nuruSessionCache.Tracks);
      return;
    }
  }
}
