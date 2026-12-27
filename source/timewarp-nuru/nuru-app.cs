#region Purpose
// Runtime NuruApp partial: terminal, exclusivity gate, and the state a built app carries.
#endregion

#region Design
// A built NuruApp holds no route table. The generator attaches delegates (RouteExecutor,
// JsonBinder, InvocationExecutor, CapabilitiesProvider, ProblemRenderer) when it intercepts Build()
// or RunAsync(), and the members that need them throw a descriptive InvalidOperationException
// when absent, so an un-intercepted app fails loudly instead of silently doing nothing.
// RunAsync and RunReplAsync bodies throw by design: the interceptor replaces every call, so
// reaching the body means the generator did not run. The generated RunAsync call goes through
// RunCliAsync (signal timeout, handler exceptions). ExecuteAsync does not.
// The generator-facing members are public but EditorBrowsable.Never because generated code in the
// consumer's assembly cannot reach internals.
// Terminal prefers the ambient NuruCallContext terminal so concurrent daemon/MCP calls write to
// their own output; ExclusiveGate serializes routes marked Exclusive().
// - ProcessTerminationTimeout: how long CLI RunAsync waits after Ctrl+C (exit 130) or SIGTERM (exit
//   143) for the handler to finish; default two seconds. null turns signal handling off and passes
//   CancellationToken.None to the handler; the CLI exception handler stays on either way. ExecuteAsync
//   and InvokeAsync do not use it, and a REPL session owns Ctrl+C itself (ReplCancellationDepth).
// - RunAsync exit code: handler return values are written as output and never set the exit code. To
//   fail, set NuruCallContext.CurrentExitCode (or Environment.ExitCode). A handler exception writes
//   its message to stderr and returns 1; OptionsValidationException still propagates.
// - ExecuteAsync(args, ct): same routing, built-ins, binding, behaviors and handler as RunAsync,
//   writing to Terminal, for library code running an app it did not build. It skips process-level
//   telemetry setup, does not catch handler exceptions, and does not listen for Ctrl+C. It uses process
//   state (Environment.ExitCode, the app terminal), so run one call at a time.
// - ExecuteAsync(args, NuruCallContext, ct): output to the context's terminal, relative paths against
//   its directory, exit code per call. Calls in separate contexts run concurrently with their own
//   service scope; [Exclusive] routes still run one at a time. A daemon host runs forwarded calls so.
// - Capabilities: built by the generator at compile time (no reflection, AOT-safe), built on first
//   access and cached; treat as read-only. CapabilitiesProvider is set by the interceptor when Build()
//   returns, or at the start of RunAsync when that Build() was not intercepted.
// - ShellCompletionProvider is set by generated code for DynamicCompletionHandler.
//   CompletionSourceRegistry holds custom completion sources configured via
//   EnableCompletion(configure: ...); ConfigureCompletionRegistry() runs the configuration once, at
//   the start of RunAsync, from generated code.
// - RouteForwarder is set when the builder calls AddServeRoute() (TimeWarp.Nuru.Daemon); null runs
//   every route in this process.
// - TelemetryLoggerFactory forwards cached loggers to the current run. FlushTelemetryAsync owns the target.
// - FlushTelemetryAsync(timeoutMs): returns immediately when no provider exists. Tracer provider, meter
//   provider and logger factory shut down in parallel; shutdown exports what is buffered, and the whole
//   flush waits at most the timeout (a blackholed endpoint costs that long; export threads are
//   background threads). timeoutMs null uses a positive OTEL_EXPORTER_OTLP_TIMEOUT, otherwise
//   DefaultTelemetryFlushTimeoutMs, 2000 ms; Timeout.Infinite waits for the export; below -1 throws.
//   ILoggerFactory has no timed shutdown, so the wait bounds its dispose. After a timeout the shutdowns
//   finish on their own threads and a CLI run exits without them. Generated RunAsync calls it when
//   telemetry is enabled.
// - The caller disposes the app after its last call. The generated service state owns the DI root and
//   cached services for the lifetime of this app, across repeated and concurrent calls.
// - CreateBuilder: the caller owns the returned builder and its disposal.
#endregion

namespace TimeWarp.Nuru;

public partial class NuruApp : IAsyncDisposable
{
  private readonly Lock ServiceStateLock = new();
  private IAsyncDisposable? ServiceStateAsyncDisposable;
  private bool Disposed;

  [EditorBrowsable(EditorBrowsableState.Never)]
  public T GetOrCreateServiceState<T>() where T : class, IAsyncDisposable, new()
  {
    lock (ServiceStateLock)
    {
      ObjectDisposedException.ThrowIf(Disposed, this);
      return (T)(ServiceStateAsyncDisposable ??= new T());
    }
  }

  public async ValueTask DisposeAsync()
  {
    IAsyncDisposable? stateAsyncDisposable;
    lock (ServiceStateLock)
    {
      if (Disposed)
        return;

      Disposed = true;
      stateAsyncDisposable = ServiceStateAsyncDisposable;
      ServiceStateAsyncDisposable = null;
    }

    GC.SuppressFinalize(this);
    if (stateAsyncDisposable is not null)
      await stateAsyncDisposable.DisposeAsync().ConfigureAwait(false);
  }

  private readonly ITerminal OwnTerminal;

  public ITerminal Terminal => NuruCallContext.CurrentNuruCallContext?.Terminal ?? OwnTerminal;

  internal SemaphoreSlim ExclusiveGateSemaphoreSlim { get; } = new(1, 1);

  private int ReplCancellationDepth;

  public TimeSpan? ProcessTerminationTimeout { get; set; } = TimeSpan.FromSeconds(2);

  internal void EnterReplCancellation() => Interlocked.Increment(ref ReplCancellationDepth);

  internal void ExitReplCancellation() => Interlocked.Decrement(ref ReplCancellationDepth);

  internal bool ReplOwnsCancellation => Volatile.Read(ref ReplCancellationDepth) > 0;
  public ReplOptions? ReplOptions { get; init; }
  public ILoggerFactory? LoggerFactory { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public ILoggerFactory TelemetryLoggerFactory { get; }

  private sealed class ForwardingLoggerFactory(NuruApp nuruApp) : ILoggerFactory
  {
    public ILogger CreateLogger(string categoryName) => new ForwardingLogger(nuruApp, categoryName);
    public void AddProvider(ILoggerProvider provider) => nuruApp.LoggerFactory?.AddProvider(provider);
    public void Dispose() { }
  }

  private sealed class ForwardingLogger(NuruApp nuruApp, string categoryName) : ILogger
  {
    private ILogger CurrentLogger => nuruApp.LoggerFactory?.CreateLogger(categoryName) ?? NullLogger.Instance;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => CurrentLogger.BeginScope(state);
    public bool IsEnabled(LogLevel logLevel) => CurrentLogger.IsEnabled(logLevel);
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
      CurrentLogger.Log(logLevel, eventId, state, exception, formatter);
  }

  public IShellCompletionProvider? ShellCompletionProvider { get; set; }

  public CompletionSourceRegistry CompletionSourceRegistry { get; } = new();

  internal Action<CompletionSourceRegistry>? CompletionRegistryConfiguration { get; set; }

  private bool CompletionRegistryConfigured;

  public void ConfigureCompletionRegistry()
  {
    if (CompletionRegistryConfigured)
      return;

    CompletionRegistryConfigured = true;
    CompletionRegistryConfiguration?.Invoke(CompletionSourceRegistry);
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Func<CapabilitiesResponse>? CapabilitiesProvider { get; set; }

  public CapabilitiesResponse CapabilitiesResponse =>
    CapabilitiesProvider?.Invoke()
    ?? throw new InvalidOperationException(
      "No generated capabilities catalog is attached to this NuruApp. " +
      "The source generator attaches it to apps whose Build() or RunAsync() call it intercepts.");

  [EditorBrowsable(EditorBrowsableState.Never)]
  public NuruJsonBinder? NuruJsonBinder { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Func<NuruApp, NuruInvocation, CancellationToken, Task<int>>? InvocationExecutor { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Func<NuruApp, SharedProblemDetails, string?>? ProblemRenderer { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public bool ProblemRendererForErrors { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public bool VerbatimRendererOutput { get; set; }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Func<NuruApp, string[], CancellationToken, Task<int>>? RouteExecutor { get; set; }

  public INuruRouteForwarder? NuruRouteForwarder { get; set; }

  public Task<int> ExecuteAsync(string[] args, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(args);
    Func<NuruApp, string[], CancellationToken, Task<int>> executor = RouteExecutor ?? throw MissingGeneratedCode();
    return executor(this, args, cancellationToken);
  }

  public async Task<int> ExecuteAsync(string[] args, NuruCallContext nuruCallContext, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(args);
    ArgumentNullException.ThrowIfNull(nuruCallContext);
    Func<NuruApp, string[], CancellationToken, Task<int>> executor = RouteExecutor ?? throw MissingGeneratedCode();
    int exitCode = await nuruCallContext.RunAsync(() => executor(this, args, cancellationToken)).ConfigureAwait(false);
    nuruCallContext.ExitCode = exitCode;
    return exitCode;
  }

  private static InvalidOperationException MissingGeneratedCode() =>
    new(
      "No generated binder is attached to this NuruApp. " +
      "The source generator attaches it to apps whose Build() or RunAsync() call it intercepts.");

  public TracerProvider? TracerProvider { get; set; }

  public MeterProvider? MeterProvider { get; set; }

  public NuruApp(ITerminal? terminal = null)
  {
    OwnTerminal = terminal ?? TimeWarpTerminal.Default;
    TelemetryLoggerFactory = new ForwardingLoggerFactory(this);
  }

  public const int DefaultTelemetryFlushTimeoutMs = 2000;

  public async Task FlushTelemetryAsync(int? timeoutMs = null)
  {
    if (timeoutMs is int explicitTimeout)
      ArgumentOutOfRangeException.ThrowIfLessThan(explicitTimeout, Timeout.Infinite, nameof(timeoutMs));

    TracerProvider? tracerProvider = TracerProvider;
    MeterProvider? meterProvider = MeterProvider;
    ILoggerFactory? loggerFactory = LoggerFactory;
    if (tracerProvider is null && meterProvider is null && loggerFactory is null)
      return;

    TracerProvider = null;
    MeterProvider = null;
    LoggerFactory = null;

    int budgetMs = timeoutMs ?? ResolveTelemetryFlushTimeoutMs();

    List<Task> shutdowns = [];
    if (tracerProvider is not null)
    {
      shutdowns.Add(Task.Run(() =>
      {
        tracerProvider.Shutdown(budgetMs);
        tracerProvider.Dispose();
      }));
    }

    if (meterProvider is not null)
    {
      shutdowns.Add(Task.Run(() =>
      {
        meterProvider.Shutdown(budgetMs);
        meterProvider.Dispose();
      }));
    }

    if (loggerFactory is not null)
      shutdowns.Add(Task.Run(loggerFactory.Dispose));

    try
    {
      await Task.WhenAll(shutdowns).WaitAsync(TimeSpan.FromMilliseconds(budgetMs)).ConfigureAwait(false);
    }
    catch (TimeoutException)
    {
    }
  }

  private static int ResolveTelemetryFlushTimeoutMs()
  {
    string? value = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_TIMEOUT");
    return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int timeoutMs) && timeoutMs > 0
      ? timeoutMs
      : DefaultTelemetryFlushTimeoutMs;
  }

#pragma warning disable CA1822 // Member does not access instance data
  public Task<int> RunAsync(string[] args)
  {
    throw new InvalidOperationException(
        "RunAsync was not intercepted. Ensure the source generator is enabled.");
  }
#pragma warning restore CA1822

#pragma warning disable CA1822 // Member does not access instance data
  public Task<int> RunReplAsync(CancellationToken cancellationToken = default)
  {
    throw new InvalidOperationException(
        "RunReplAsync was not intercepted. Ensure AddRepl() is called and the source generator is enabled.");
  }
#pragma warning restore CA1822

  [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
    Justification = "Builder ownership is transferred to caller who is responsible for disposal")]
  public static NuruAppBuilder CreateBuilder()
  {
    return new NuruAppBuilder();
  }
}
