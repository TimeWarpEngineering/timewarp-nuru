#region Purpose
// The CLI RunAsync boundary: cancel on Ctrl+C and SIGTERM, and turn a handler exception into exit code 1.
#endregion

#region Design
// Generated RunAsync_Intercepted calls RunCliAsync around ExecuteRouteAsync. ExecuteAsync and
// InvokeAsync do not, so a daemon or MCP host still sees handler exceptions.
// Ctrl+C is Posix SIGINT, and Terminal.CancelKeyPress for any terminal but the console (TestTerminal
// raises it). Ctrl+Break (SIGQUIT) is a Ctrl+C. SIGTERM is the same wait with exit code 143. One
// signal arms one timeout; a second signal does not restart it. The arm flag collapses a signal that
// arrives twice. The console terminal (TimeWarpTerminal) forwards CancelKeyPress to
// Console.CancelKeyPress, whose first subscription initializes the console: about 5 ms on a cold
// Linux start, more than the rest of a run (task 501). Console.CancelKeyPress is SIGINT and SIGQUIT,
// so the Posix registrations already cover it; it is used only when they fail. The Posix registrations
// are process-wide: created by the first CLI run and kept, so a run does not pay to create and dispose
// three of them (about 2 µs per warm run, task 501). A signal goes to every run in progress. With none
// in progress nothing sets Cancel and the default action runs, as it did with no registration. The wait is Task.Delay, not a wait
// inside the signal handler. Null ProcessTerminationTimeout skips registration and passes
// CancellationToken.None. The exception handler stays on.
// While a REPL session owns the signal, this registration does not cancel and does not set
// Cancel, so the session's own handler still runs and the session stays up.
// OptionsValidationException is rethrown: it is thrown while options are created, before the
// handler, and the caller is the place that sees a bad configuration. Handler failures are read
// from the task, not caught as Exception, so the process boundary does not need a CA1031 suppression.
// When the timeout wins, the handler task is observed so a later exception is not unobserved, and
// its cancellation source stays alive because the handler may still read the token.
// Cancel() runs registrations on the calling thread, so a cooperating handler can finish and
// RunWithSignalsAsync can dispose the delay source before TryArm reads .Token. Capture the delay
// token before Cancel(); CompleteAfterTimeoutAsync already swallows ObjectDisposedException.
#endregion

namespace TimeWarp.Nuru;

public partial class NuruApp
{
  private const int SigintExitCode = 130;
  private const int SigtermExitCode = 143;

  private static readonly Lock SignalGateLock = new();
  private static Func<int, bool>[] SignalRuns = [];
  private static bool SignalsRegistered;
  private static PosixSignalRegistration? InterruptPosixSignalRegistration;
  private static PosixSignalRegistration? QuitPosixSignalRegistration;
  private static PosixSignalRegistration? TerminatePosixSignalRegistration;

  [EditorBrowsable(EditorBrowsableState.Never)]
  public static Task<int> RunCliAsync(
    NuruApp nuruApp,
    string[] args,
    Func<NuruApp, string[], CancellationToken, Task<int>> execute)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    ArgumentNullException.ThrowIfNull(args);
    ArgumentNullException.ThrowIfNull(execute);

    TimeSpan? timeout = nuruApp.ProcessTerminationTimeout;
    if (timeout is null)
    {
      return ObserveResultAsync(
        nuruApp,
        execute(nuruApp, args, CancellationToken.None),
        static () => false,
        static () => 0);
    }

    if (timeout.Value < TimeSpan.Zero)
    {
      throw new ArgumentOutOfRangeException(
        nameof(nuruApp),
        timeout.Value,
        "ProcessTerminationTimeout cannot be negative.");
    }

    return RunWithSignalsAsync(nuruApp, args, execute, timeout.Value);
  }

  private static async Task<int> RunWithSignalsAsync(
    NuruApp nuruApp,
    string[] args,
    Func<NuruApp, string[], CancellationToken, Task<int>> execute,
    TimeSpan timeout)
  {
    CancellationTokenSource? runCancellationTokenSource = new();
    CancellationTokenSource delayCancellationTokenSource = new();
    CancellationTokenSource signalCancellationTokenSource = runCancellationTokenSource;
    TaskCompletionSource<int> forcedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int armed = 0;
    int signalCode = SigintExitCode;

    bool TryArm(int code)
    {
      if (nuruApp.ReplOwnsCancellation)
        return false;

      if (Interlocked.Exchange(ref armed, 1) != 0)
        return true;

      Volatile.Write(ref signalCode, code);
      CancellationToken delayCancellationToken;
      try
      {
        delayCancellationToken = delayCancellationTokenSource.Token;
      }
      catch (ObjectDisposedException)
      {
        return true;
      }

      try
      {
        signalCancellationTokenSource.Cancel();
      }
      catch (ObjectDisposedException)
      {
      }
      catch (AggregateException)
      {
      }

      _ = CompleteAfterTimeoutAsync(timeout, code, forcedTaskCompletionSource, delayCancellationToken);
      return true;
    }

    void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs consoleCancelEventArgs)
    {
      if (TryArm(SigintExitCode))
        consoleCancelEventArgs.Cancel = true;
    }

    Func<int, bool> arm = TryArm;
    Task<int>? run = null;
    ITerminal terminal = nuruApp.Terminal;
    bool keyPressSubscribed = false;
    try
    {
      bool ctrlCSignalled = EnterSignalScope(arm);
      if (terminal is not TimeWarpTerminal || !ctrlCSignalled)
      {
        terminal.CancelKeyPress += OnCancelKeyPress;
        keyPressSubscribed = true;
      }

      run = execute(nuruApp, args, signalCancellationTokenSource.Token);
      Task<int> winner = await Task.WhenAny(run, forcedTaskCompletionSource.Task).ConfigureAwait(false);
      if (!ReferenceEquals(winner, run))
      {
        ReleaseWhenComplete(run, signalCancellationTokenSource);
        runCancellationTokenSource = null;
        return await forcedTaskCompletionSource.Task.ConfigureAwait(false);
      }

      return await ObserveResultAsync(
        nuruApp,
        run,
        () => signalCancellationTokenSource.IsCancellationRequested,
        () => Volatile.Read(ref signalCode)).ConfigureAwait(false);
    }
    finally
    {
      if (keyPressSubscribed)
        terminal.CancelKeyPress -= OnCancelKeyPress;

      ExitSignalScope(arm);
      await delayCancellationTokenSource.CancelAsync().ConfigureAwait(false);
      delayCancellationTokenSource.Dispose();
      runCancellationTokenSource?.Dispose();
    }
  }

  private static async Task CompleteAfterTimeoutAsync(
    TimeSpan timeout,
    int code,
    TaskCompletionSource<int> forcedTaskCompletionSource,
    CancellationToken delayCancellationToken)
  {
    try
    {
      await Task.Delay(timeout, delayCancellationToken).ConfigureAwait(false);
      forcedTaskCompletionSource.TrySetResult(code);
    }
    catch (OperationCanceledException)
    {
    }
    catch (ObjectDisposedException)
    {
    }
  }

  private static bool EnterSignalScope(Func<int, bool> arm)
  {
    lock (SignalGateLock)
    {
      if (!SignalsRegistered)
      {
        SignalsRegistered = true;
        InterruptPosixSignalRegistration = TryRegister(PosixSignal.SIGINT, SigintExitCode);
        QuitPosixSignalRegistration = TryRegister(PosixSignal.SIGQUIT, SigintExitCode);
        TerminatePosixSignalRegistration = TryRegister(PosixSignal.SIGTERM, SigtermExitCode);
      }

      Func<int, bool>[] runs = new Func<int, bool>[SignalRuns.Length + 1];
      SignalRuns.CopyTo(runs, 0);
      runs[^1] = arm;
      Volatile.Write(ref SignalRuns, runs);
      return InterruptPosixSignalRegistration is not null && QuitPosixSignalRegistration is not null;
    }
  }

  private static void ExitSignalScope(Func<int, bool> arm)
  {
    lock (SignalGateLock)
    {
      int index = Array.IndexOf(SignalRuns, arm);
      if (index < 0)
        return;

      Func<int, bool>[] runs = new Func<int, bool>[SignalRuns.Length - 1];
      Array.Copy(SignalRuns, 0, runs, 0, index);
      Array.Copy(SignalRuns, index + 1, runs, index, runs.Length - index);
      Volatile.Write(ref SignalRuns, runs);
    }
  }

  private static PosixSignalRegistration? TryRegister(PosixSignal posixSignal, int exitCode)
  {
    try
    {
      return PosixSignalRegistration.Create(posixSignal, posixSignalContext =>
      {
        bool cancel = false;
        foreach (Func<int, bool> arm in Volatile.Read(ref SignalRuns))
          cancel |= arm(exitCode);

        if (cancel)
          posixSignalContext.Cancel = true;
      });
    }
    catch (PlatformNotSupportedException)
    {
      return null;
    }
  }

  private static async Task<int> ObserveResultAsync(
    NuruApp nuruApp,
    Task<int> run,
    Func<bool> signalled,
    Func<int> signalCode)
  {
    await Task.WhenAny(run).ConfigureAwait(false);

    if (run.IsCompletedSuccessfully)
      return run.GetAwaiter().GetResult();

    if (run.IsCanceled)
    {
      if (signalled())
        return signalCode();

      return await ReportCancellationAsync(nuruApp, run).ConfigureAwait(false);
    }

    Exception failureException = UnwrapHandlerFailure(run.Exception);
    if (failureException is OptionsValidationException)
      ExceptionDispatchInfo.Capture(failureException).Throw();

    await ReportHandlerFailureAsync(nuruApp, failureException).ConfigureAwait(false);
    return 1;
  }

  private static async Task<int> ReportCancellationAsync(NuruApp nuruApp, Task<int> run)
  {
    try
    {
      return run.GetAwaiter().GetResult();
    }
    catch (OperationCanceledException operationCanceledException)
    {
      await ReportHandlerFailureAsync(nuruApp, operationCanceledException).ConfigureAwait(false);
      return 1;
    }
  }

  private static Exception UnwrapHandlerFailure(AggregateException? aggregateException)
  {
    if (aggregateException is null)
      return new InvalidOperationException("The handler failed without an exception.");

    foreach (Exception innerException in aggregateException.Flatten().InnerExceptions)
    {
      if (innerException is OptionsValidationException)
        return innerException;
    }

    return aggregateException.GetBaseException();
  }

  private static Task ReportHandlerFailureAsync(NuruApp nuruApp, Exception exception)
  {
    string message = exception.Message;
    if (string.IsNullOrEmpty(message))
      message = exception.GetType().Name;

    return nuruApp.Terminal.WriteErrorLineAsync(message);
  }

  private static void ReleaseWhenComplete(Task run, CancellationTokenSource runCancellationTokenSource)
  {
    _ = run.ContinueWith(
      static (completed, state) =>
      {
        _ = completed.Exception;
        ((CancellationTokenSource)state!).Dispose();
      },
      runCancellationTokenSource,
      CancellationToken.None,
      TaskContinuationOptions.ExecuteSynchronously,
      TaskScheduler.Default);
  }
}
