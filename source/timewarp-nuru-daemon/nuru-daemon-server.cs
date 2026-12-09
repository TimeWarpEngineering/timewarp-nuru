#region Purpose
// The serve side of a served Nuru app: listen on a per-user Unix domain socket and run forwarded calls.
#endregion

#region Design
// Calls run concurrently. Each one runs in its own NuruCallContext (TimeWarp.Nuru core): a TestTerminal that
// collects what the route writes (through the terminal or, routed per call, Console.Out/Error), the
// client's working directory, and its own exit code and service scope. Nothing on the call path touches
// process state: no Console.SetOut, no Directory.SetCurrentDirectory, no Environment.ExitCode. Routes
// marked [Exclusive] (and every call when NuruDaemonOptions.ExclusiveCalls is set) take the app's exclusive
// gate, so they run one at a time against each other. ping and stop never wait for calls. A call is
// cancelled, alone, when its client disconnects. An invoke renders in the call's context
// (NuruApp.RenderAsync with the call), so the exit code its handler set and its directory carry into render.
//
// One server per socket: a server holds an exclusive lock on <socket>.lock from before its stale-socket
// check until after it deletes its socket. Only the lock holder deletes or binds the socket path, so a
// second start (or a transient connect failure) can never unlink a live server's socket; a crashed
// server's lock is released by the OS, and the next server deletes its socket file. The build id is
// fixed when the server starts (a rebuild while it runs must not make it claim the new build), and a
// run or invoke that names another build is refused. Ping reports the build's entry file and write time,
// and serve --status lists every build's server of the app in the default socket directory (the
// default socket is per build), so a user sees which build serves. The idle timer counts from the
// last call to finish and never fires while a call runs. The served app is marked so its own forwarder declines (no loop): generated
// code in this process runs every route locally.
// An invoke's bind failure and an escaped exception are rendered with the app's problem renderer when it has
// one (through NuruProblems), so a forwarded MCP call gets the text an in-process one would. A run
// (argv) keeps its plain exception text unless the app called UseProblemRendererForErrors().
//
// RunAsync: the socket the launching client resolved (NURU_DAEMON_LAUNCH_SOCKET) wins over the options
// so the server listens where the client probes. Both that variable and NURU_DAEMON_DETACHED are
// cleared at start so handlers' child processes do not inherit them. A detached server writes nothing
// to the inherited streams. The lock is held for the server's whole life, so the stale check, delete
// and bind are never interleaved with another server's start or shutdown. A server answers a ping only
// while it holds the lock, unless it predates the lock. A socket file left behind by a server that did
// not stop cleanly is deleted under the lock. The listener uses the system maximum backlog because
// calls run concurrently and many clients may connect at once. AcquireServerLockAsync: FileShare.None
// is an exclusive advisory lock on Unix that the OS drops when the process dies; while another server
// holds it, give up as soon as that server answers, or after the start timeout (it may be finishing a
// call before it exits). TryDelete is best effort because the next server deletes a stale socket.
//
// Session: the listener is closed at once on stop so a stop is visible while calls finish. A request
// line must arrive within 30 seconds. A client that closes its side before the response cancels only
// its own call (CancelOnDisconnectAsync). A cancelled call returns exit code 130 and a handler failure
// returns exit code 1 with the message on standard error. If the problem renderer throws, the plain
// message is used so the original error is not hidden. The client's working directory is used only
// when it exists on the server's machine. Each call gets a plain-text terminal without color and not
// interactive. Environment.ExitCode is never read for a call.
#endregion

namespace TimeWarp.Nuru.Daemon;

public static partial class NuruDaemonServer
{
  public const string DetachedEnvironmentVariable = "NURU_DAEMON_DETACHED";

  internal const string LaunchSocketEnvironmentVariable = "NURU_DAEMON_LAUNCH_SOCKET";

  private static readonly ConditionalWeakTable<NuruApp, object> ServingApps = [];

  private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

  public static bool IsServing(NuruApp app)
  {
    ArgumentNullException.ThrowIfNull(app);
    return ServingApps.TryGetValue(app, out _);
  }

  public static async Task<int> RunAsync(NuruApp app, NuruDaemonOptions? options = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(app);
    NuruDaemonOptions daemonOptions = options?.Clone() ?? new NuruDaemonOptions();
    string socketPath = TakeLaunchedSocketPath() ?? daemonOptions.ResolveSocketPath(app);
    bool detached = Environment.GetEnvironmentVariable(DetachedEnvironmentVariable) == "1";
    if (detached)
      Environment.SetEnvironmentVariable(DetachedEnvironmentVariable, null);
    string name = app.Capabilities.Name;

    try
    {
      NuruDaemonPaths.EnsureSocketDirectory(socketPath);
    }
    catch (Exception exception) when (exception is NuruDaemonException or IOException or UnauthorizedAccessException)
    {
      await app.Terminal.WriteErrorLineAsync(exception.Message.StartsWith("Error:", StringComparison.Ordinal) ? exception.Message : "Error: " + exception.Message).ConfigureAwait(false);
      return 1;
    }

    (FileStream? serverLock, string? lockFailure) = await AcquireServerLockAsync(app, socketPath, daemonOptions.StartTimeout, cancellationToken).ConfigureAwait(false);
    if (serverLock is null)
    {
      await app.Terminal.WriteErrorLineAsync(lockFailure).ConfigureAwait(false);
      return 1;
    }

    using (serverLock)
    {
      if (await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false) is NuruDaemonStatus running)
      {
        await app.Terminal.WriteErrorLineAsync(AlreadyRunning(name, socketPath, running)).ConfigureAwait(false);
        return 1;
      }

      if (File.Exists(socketPath))
        File.Delete(socketPath);

      using Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
      try
      {
        listener.Bind(new UnixDomainSocketEndPoint(socketPath));
      }
      catch (SocketException exception) when (exception.SocketErrorCode == SocketError.AddressAlreadyInUse)
      {
        NuruDaemonStatus? other = await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
        await app.Terminal.WriteErrorLineAsync(other is not null
          ? AlreadyRunning(name, socketPath, other)
          : $"Error: another process took {socketPath} while this {name} server was starting.").ConfigureAwait(false);
        return 1;
      }

      bool bound = false;
      try
      {
        NuruDaemonPaths.RestrictSocketFile(socketPath);
        listener.Listen();
        bound = true;
      }
      finally
      {
        if (!bound)
          TryDelete(socketPath);
      }

      (TextWriter Out, TextWriter Error)? previous = detached ? ConsoleRedirect.Redirect(TextWriter.Null, TextWriter.Null) : null;
      using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      using PosixSignalRegistration? interrupt = TryRegister(PosixSignal.SIGINT, stopping);
      using PosixSignalRegistration? terminate = TryRegister(PosixSignal.SIGTERM, stopping);
      ServingApps.AddOrUpdate(app, new object());
      try
      {
        if (!detached)
        {
          string idle = daemonOptions.IdleTimeout > TimeSpan.Zero
            ? $"stops after {daemonOptions.IdleTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} s idle"
            : "no idle timeout";
          await app.Terminal.WriteErrorLineAsync($"Serving {name} on {socketPath} ({idle}). Ctrl+C or '{string.Join(' ', daemonOptions.ServeArguments)} --stop' stops it.").ConfigureAwait(false);
        }

        Session session = new(app, daemonOptions, socketPath, NuruDaemonPaths.GetBuild(app), listener, stopping);
        await session.RunAsync().ConfigureAwait(false);
      }
      finally
      {
        ServingApps.Remove(app);
        TryDelete(socketPath);
        if (previous is { } writers)
          ConsoleRedirect.Restore(writers);
      }
    }

    return 0;
  }

  public static async Task<int> StatusAsync(NuruApp app, NuruDaemonOptions? options = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(app);
    NuruDaemonOptions daemonOptions = options ?? new NuruDaemonOptions();
    string socketPath = daemonOptions.ResolveSocketPath(app);
    string name = app.Capabilities.Name;
    if (NuruDaemonPaths.CheckSocketDirectory(socketPath) is { } unsafeDirectory)
    {
      await app.Terminal.WriteErrorLineAsync(unsafeDirectory).ConfigureAwait(false);
      return 1;
    }

    NuruDaemonBuild build = NuruDaemonPaths.GetBuild(app);
    NuruDaemonStatus? status = await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (status is null)
    {
      await app.Terminal.WriteLineAsync($"{name} server is not running ({socketPath}).").ConfigureAwait(false);
    }
    else
    {
      string other = status.BuildId == build.Id ? "" : $"; that is another build, this is {build.Describe()}";
      await app.Terminal.WriteLineAsync(
        $"{name} server is running: pid {status.ProcessId.ToString(CultureInfo.InvariantCulture)}, {status.DescribeBuild()}, socket {status.SocketPath}{other}.").ConfigureAwait(false);
    }

    if (daemonOptions.UsesDefaultSocket)
    {
      foreach (string path in NuruDaemonPaths.FindDefaultSocketPaths(name))
      {
        if (string.Equals(path, socketPath, StringComparison.Ordinal))
          continue;

        if (await NuruDaemonClient.PingAsync(path, cancellationToken).ConfigureAwait(false) is not { } another || another.Name != name)
          continue;

        await app.Terminal.WriteLineAsync(
          $"Also serving {name}: pid {another.ProcessId.ToString(CultureInfo.InvariantCulture)}, {another.DescribeBuild()}, socket {path}. "
          + $"Stop it with 'serve --stop' from that build, or with {NuruDaemonOptions.SocketPathEnvironmentVariable}={path} set.").ConfigureAwait(false);
      }
    }

    return status is null ? 1 : 0;
  }

  public static async Task<int> StopAsync(NuruApp app, NuruDaemonOptions? options = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(app);
    NuruDaemonClient client = new(options);
    string name = app.Capabilities.Name;
    bool stopped = await client.StopAsync(app, cancellationToken).ConfigureAwait(false);
    await app.Terminal.WriteLineAsync(stopped ? $"{name} server stopped." : $"{name} server is not running.").ConfigureAwait(false);
    return 0;
  }

  private static string? TakeLaunchedSocketPath()
  {
    string? launched = Environment.GetEnvironmentVariable(LaunchSocketEnvironmentVariable);
    if (launched is null)
      return null;

    Environment.SetEnvironmentVariable(LaunchSocketEnvironmentVariable, null);
    return Path.IsPathFullyQualified(launched) ? launched : null;
  }

  private static async Task<(FileStream? Lock, string? Failure)> AcquireServerLockAsync(
    NuruApp app, string socketPath, TimeSpan timeout, CancellationToken cancellationToken)
  {
    string lockPath = socketPath + ".lock";
    string name = app.Capabilities.Name;
    long deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
    while (true)
    {
      try
      {
        return (new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None), null);
      }
      catch (UnauthorizedAccessException exception)
      {
        return (null, $"Error: cannot open the {name} server lock {lockPath}: {exception.Message}");
      }
      catch (IOException)
      {
      }

      if (await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false) is NuruDaemonStatus running)
        return (null, AlreadyRunning(name, socketPath, running));

      if (Environment.TickCount64 >= deadline)
        return (null, $"Error: another {name} server holds {lockPath} and does not answer on {socketPath}.");

      await Task.Delay(50, cancellationToken).ConfigureAwait(false);
    }
  }

  private static string AlreadyRunning(string name, string socketPath, NuruDaemonStatus running) =>
    $"Error: a {name} server is already running on {socketPath} (pid {running.ProcessId.ToString(CultureInfo.InvariantCulture)}).";

  private static PosixSignalRegistration? TryRegister(PosixSignal signal, CancellationTokenSource stopping)
  {
    try
    {
      return PosixSignalRegistration.Create(signal, context =>
      {
        context.Cancel = true;
        stopping.Cancel();
      });
    }
    catch (PlatformNotSupportedException)
    {
      return null;
    }
  }

  private static void TryDelete(string path)
  {
    try
    {
      File.Delete(path);
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }
  }
}
