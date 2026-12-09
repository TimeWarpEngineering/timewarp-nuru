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
  private readonly IServiceProvider? Root;
  private readonly IServiceScope? Scope;
  private readonly bool ResetSession;
  private readonly Action<IServiceScope?>? SetScope;

  private NuruCommandLease
  (
    IServiceProvider? root,
    IServiceScope? scope,
    bool resetSession,
    Action<IServiceScope?>? setScope
  )
  {
    Root = root;
    Scope = scope;
    ResetSession = resetSession;
    SetScope = setScope;
  }

  public static NuruCommandLease Enter
  (
    IServiceProvider root,
    bool fromRepl,
    Action<IServiceScope?> setScope,
    bool hostRepl = false,
    bool isolatedCall = false
  )
  {
    ArgumentNullException.ThrowIfNull(root);
    ArgumentNullException.ThrowIfNull(setScope);

    if (isolatedCall && !fromRepl)
    {
      IServiceScope callScope = root.CreateScope();
      setScope(callScope);
      root.GetService<NuruCommandCache>()?.Begin();
      return new NuruCommandLease(root, callScope, resetSession: true, setScope);
    }

    if (hostRepl && !fromRepl)
    {
      setScope(null);
      return new NuruCommandLease(root: null, scope: null, resetSession: false, setScope);
    }

    NuruCommandCache? commands = root.GetService<NuruCommandCache>();

    if (!fromRepl)
    {
      setScope(null);
      commands?.Begin();
      return new NuruCommandLease(root, scope: null, resetSession: true, setScope);
    }

    IServiceScope scope = root.CreateScope();
    setScope(scope);
    commands?.Begin();
    return new NuruCommandLease(root, scope, resetSession: false, setScope);
  }

  public static async ValueTask ResetSessionAsync(IServiceProvider? root)
  {
    if (root is null)
      return;

    NuruSessionCache? session = root.GetService<NuruSessionCache>();
    if (session is not null)
      await session.ResetAsync().ConfigureAwait(false);
  }

  public async ValueTask DisposeAsync()
  {
    if (Root is null)
      return;

    NuruCommandCache? commands = Root.GetService<NuruCommandCache>();
    if (commands is not null)
      await commands.EndAsync(disposeInstances: Scope is null).ConfigureAwait(false);

    if (Scope is not null)
    {
      NuruSessionCache? session = Root.GetService<NuruSessionCache>();
      if (session is not null)
        ReleaseSessionInstances(Scope, session);

      if (Scope is IAsyncDisposable asyncScope)
        await asyncScope.DisposeAsync().ConfigureAwait(false);
      else
        Scope.Dispose();

      SetScope?.Invoke(null);
    }

    if (ResetSession)
      await ResetSessionAsync(Root).ConfigureAwait(false);
  }

  [UnconditionalSuppressMessage(
    "Trimming",
    "IL2075",
    Justification = "Microsoft.Extensions.DependencyInjection stores scope-owned disposables in a private list. Session instances are transients so a later invocation can replace them, and a command scope must not dispose them.")]
  private static void ReleaseSessionInstances(IServiceScope scope, NuruSessionCache session)
  {
    for (Type? type = scope.GetType(); type is not null; type = type.BaseType)
    {
      FieldInfo? field = type.GetField("_disposables", BindingFlags.Instance | BindingFlags.NonPublic);
      if (field?.GetValue(scope) is not List<object> disposables)
        continue;

      disposables.RemoveAll(session.Tracks);
      return;
    }
  }
}
