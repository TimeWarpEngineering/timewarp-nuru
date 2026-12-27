#region Purpose
// Per-call state for route execution that runs concurrently in one process (a daemon or MCP host):
// the call's terminal, working directory and exit code.
#endregion

#region Design
// The context flows with the call through an AsyncLocal, so generated code, handlers and services read the
// current call without a parameter. NuruApp.Terminal, the DI ITerminal (NuruCallTerminal) and the generated
// exit-code reads and writes (CurrentExitCode) follow it. With no context (a plain CLI run, the REPL),
// everything falls back to process state exactly as before: the app's terminal, Environment.ExitCode and
// Environment.CurrentDirectory. Generated DI also keys its per-call service scope on the context being set.
// Console writes are not process-safe to swap per call; with CaptureConsole the context asks the console
// router (installed once, see NuruConsoleRouter) to send Console.Out/Error writes made in this call to the
// call's terminal. A call context is entered only by EnterAsync-style helpers on NuruApp, never by user code
// setting Current, so the previous context is always restored.
// RunAsync must stay an async method that awaits the delegate: the async method restores the caller's
// ExecutionContext on return, so Current reverts by itself. Returning the task without await would leak
// this context to the caller. Nested calls inherit an immutable snapshot of the caller’s gates so siblings
// can acquire their own gates independently. Restore any host-held gates when the nested call exits.
// WorkingDirectory is always absolute: a null or empty argument uses the current call's directory, else the
// process directory, and a relative one is resolved against that. CaptureConsole defaults to false.
// The States dictionary holds per-call state other components keep for this call (generated DI, the command
// and session caches), keyed by reference.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruCallContext
{
  private static readonly AsyncLocal<NuruCallContext?> CurrentContextAsyncLocal = new();

  private readonly ConcurrentDictionary<object, object> States = new(ReferenceEqualityComparer.Instance);

  public NuruCallContext(ITerminal terminal, string? workingDirectory = null)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    Terminal = terminal;
    WorkingDirectory = string.IsNullOrEmpty(workingDirectory)
      ? CurrentDirectory
      : Path.GetFullPath(workingDirectory, CurrentDirectory);
  }

  public static NuruCallContext? CurrentNuruCallContext => CurrentContextAsyncLocal.Value;

  public ITerminal Terminal { get; }

  public string WorkingDirectory { get; }

  public int ExitCode { get; set; }

  public bool CaptureConsole { get; init; }

  public static string CurrentDirectory => CurrentNuruCallContext?.WorkingDirectory ?? Environment.CurrentDirectory;

  public static int CurrentExitCode
  {
    get => CurrentNuruCallContext is { } nuruCallContext ? nuruCallContext.ExitCode : Environment.ExitCode;
    set
    {
      if (CurrentNuruCallContext is { } nuruCallContext)
        nuruCallContext.ExitCode = value;
      else
        Environment.ExitCode = value;
    }
  }

  internal ImmutableHashSet<SemaphoreSlim> HeldExclusiveGates { get; set; } = [];

  public static string GetFullPath(string path)
  {
    ArgumentNullException.ThrowIfNull(path);
    return Path.GetFullPath(path, CurrentDirectory);
  }

  internal static NuruCallContext ForNestedCall(ITerminal fallbackTerminal) =>
    CurrentNuruCallContext is { } currentNuruCallContext
      ? new NuruCallContext(currentNuruCallContext.Terminal, currentNuruCallContext.WorkingDirectory) { CaptureConsole = currentNuruCallContext.CaptureConsole }
      : new NuruCallContext(fallbackTerminal);

  internal T GetState<T>(object owner, Func<T> create)
    where T : class =>
    (T)States.GetOrAdd(owner, static (_, factory) => factory(), create);

  internal async Task<T> RunAsync<T>(Func<Task<T>> run)
  {
    if (CaptureConsole)
      NuruConsoleRouter.EnsureInstalled();

    ImmutableHashSet<SemaphoreSlim> originalGates = HeldExclusiveGates;
    if (CurrentNuruCallContext is { } parentNuruCallContext)
      HeldExclusiveGates = originalGates.Union(parentNuruCallContext.HeldExclusiveGates);

    CurrentContextAsyncLocal.Value = this;
    try
    {
      return await run().ConfigureAwait(false);
    }
    finally
    {
      HeldExclusiveGates = originalGates;
    }
  }
}
