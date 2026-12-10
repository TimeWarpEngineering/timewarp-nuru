#region Purpose
// Helpers for the concurrency tests (task 508-016): hold handlers inside a call, count how many run at
// once, and write to the console directly.
// Compiled into the routing, daemon, and McpHost test runfiles and once into the CI multi-mode assembly.
// Global namespace, because handler lambdas are copied into generated code that sees only file-level
// usings.
#endregion

#region Design
// CallBlocker completes its wait when the expected number of handlers have entered or been cancelled.
// A blocked handler resumes on its release by name or on its call's cancellation.
// CcPathResult resolves its name as a path against the call's directory while rendering.
#endregion

#pragma warning disable CA1050 // Global on purpose; see above.

public static class CcConsole
{
#pragma warning disable RS0030 // The point is a direct console write.
  public static Task WriteLineAsync(string text) => Console.Out.WriteLineAsync(text);
#pragma warning restore RS0030
}

public sealed class CcRendezvous(int expected)
{
  private readonly ConcurrentDictionary<string, TaskCompletionSource> Releases = new();
  private readonly TaskCompletionSource AllTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private readonly ConcurrentQueue<string> CancelledConcurrentQueue = new();
  private int Entered;
  private volatile bool ReleasedAll;

  public static CcRendezvous CurrentCcRendezvous { get; set; } = new(1);

  public Task AllEntered => AllTaskCompletionSource.Task;

  public IReadOnlyList<string> CancelledNames => [.. CancelledConcurrentQueue];

  public async Task EnterAsync(string name, CancellationToken cancellationToken)
  {
    TaskCompletionSource releaseTaskCompletionSource = Gate(name);
    Arrive();
    await releaseTaskCompletionSource.Task.WaitAsync(cancellationToken);
  }

  public void Cancelled(string name)
  {
    CancelledConcurrentQueue.Enqueue(name);
    Arrive();
  }

  public async Task EnteredAtLeast(int count)
  {
    while (Volatile.Read(ref Entered) < count)
      await Task.Delay(10);
  }

  public void Release(string name) => Gate(name).TrySetResult();

  public void ReleaseAll()
  {
    ReleasedAll = true;
    foreach (TaskCompletionSource releaseTaskCompletionSource in Releases.Values)
      releaseTaskCompletionSource.TrySetResult();
  }

  private void Arrive()
  {
    if (Interlocked.Increment(ref Entered) >= expected)
      AllTaskCompletionSource.TrySetResult();
  }

  private TaskCompletionSource Gate(string name)
  {
    TaskCompletionSource releaseTaskCompletionSource = Releases.GetOrAdd(name, static _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
    if (ReleasedAll)
      releaseTaskCompletionSource.TrySetResult();
    return releaseTaskCompletionSource;
  }
}

public sealed class CcTracker
{
  private int Active;
  private int Max;
  private int Count;

  public static CcTracker CurrentCcTracker { get; set; } = new();

  public int MaxActive => Volatile.Read(ref Max);

  public int Runs => Volatile.Read(ref Count);

  public async Task<int> RunAsync(int value)
  {
    int now = Interlocked.Increment(ref Active);
    int seen;
    do
    {
      seen = Volatile.Read(ref Max);
    }
    while (now > seen && Interlocked.CompareExchange(ref Max, now, seen) != seen);

    await Task.Delay(40);
    Interlocked.Decrement(ref Active);
    Interlocked.Increment(ref Count);
    return value;
  }
}

public sealed record CcPathResult(string Name);

public sealed class CcPathRenderer : TimeWarp.Contracts.IResponseRenderer<CcPathResult>
{
  public string Render(CcPathResult response)
  {
    ArgumentNullException.ThrowIfNull(response);
    return $"{response.Name}->{TimeWarp.Nuru.NuruCallContext.GetFullPath(response.Name)}";
  }
}
