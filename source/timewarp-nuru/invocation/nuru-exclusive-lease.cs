#region Purpose
// The per-app gate that exclusive calls take ([Exclusive], .Exclusive(), a host's ExclusiveCalls option).
#endregion

#region Design
// One SemaphoreSlim per NuruApp. Generated code takes it around the behaviors and handler of an exclusive
// route; a host with ExclusiveCalls takes it around the whole call. The holder is recorded on the
// NuruCallContext (an AsyncLocal set inside an async method would not reach the caller), so a call that
// already holds the gate (a host-wide exclusive call reaching an exclusive route, or a nested call) does not
// wait for itself. Outside a call context nothing runs concurrently, so the gate is not taken.
#endregion

namespace TimeWarp.Nuru;

[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class NuruExclusiveLease : IAsyncDisposable
{
  public static NuruExclusiveLease EmptyNuruExclusiveLease { get; } = new(null, null);

  private readonly SemaphoreSlim? GateSemaphoreSlim;
  private NuruCallContext? HolderNuruCallContext;

  private NuruExclusiveLease(SemaphoreSlim? gateSemaphoreSlim, NuruCallContext? holderNuruCallContext)
  {
    GateSemaphoreSlim = gateSemaphoreSlim;
    HolderNuruCallContext = holderNuruCallContext;
  }

  public static Task<NuruExclusiveLease> EnterAsync(NuruApp nuruApp, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    return NuruCallContext.CurrentNuruCallContext is { } nuruCallContext ? EnterAsync(nuruApp, nuruCallContext, cancellationToken) : Task.FromResult(EmptyNuruExclusiveLease);
  }

  public static async Task<NuruExclusiveLease> EnterAsync(NuruApp nuruApp, NuruCallContext nuruCallContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    ArgumentNullException.ThrowIfNull(nuruCallContext);
    if (nuruCallContext.HeldExclusiveGates.Contains(nuruApp.ExclusiveGateSemaphoreSlim))
      return EmptyNuruExclusiveLease;

    await nuruApp.ExclusiveGateSemaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
    nuruCallContext.HeldExclusiveGates = nuruCallContext.HeldExclusiveGates.Add(nuruApp.ExclusiveGateSemaphoreSlim);
    return new NuruExclusiveLease(nuruApp.ExclusiveGateSemaphoreSlim, nuruCallContext);
  }

  public ValueTask DisposeAsync()
  {
    if (Interlocked.Exchange(ref HolderNuruCallContext, null) is { } holderNuruCallContext)
    {
      holderNuruCallContext.HeldExclusiveGates = holderNuruCallContext.HeldExclusiveGates.Remove(GateSemaphoreSlim!);
      GateSemaphoreSlim!.Release();
    }

    return ValueTask.CompletedTask;
  }
}
