#region Purpose
// The CLI side of a served Nuru app: probe the socket, start the server when asked, forward calls.
#endregion

#region Design
// Probe-or-start: a reachable server from the same build takes the call. A server from another build is
// never stopped and never used: it may be serving another client's call right now, and
// stopping it would cancel that call and throw away its warm state. The default socket is per build, so
// this happens only when builds share a fixed socket (socketPath or NURU_DAEMON_SOCKET); the call then
// runs here in Auto mode and fails with --daemon or AutoStart, naming both builds and 'serve --stop'.
// A server this client starts is used only once a ping reports this build, and the call itself carries
// the build id so the server refuses it otherwise. With no server, the call runs here unless --daemon or
// AutoStart asks to start one. A connect failure before the request is sent falls back to local in Auto
// mode; once the request is sent the call is never retried locally, because the handler may already
// have run. --json-args values are inlined so the server never reads this process's stdin or resolves
// @path itself, and the client's directory travels with the call. ForwardAsync never forwards when
// this process is itself the server (it runs every route itself). TryConnectAsync refuses a socket in
// a directory other users can write, since the file may belong to someone else's server. PingAsync
// treats a server that does not answer within its timeout as unusable, because a live server answers
// ping without waiting for calls. StopAsync ignores a failure while the stop is answered (the server
// may stop mid-reply or may not be one we understand) and waits until the socket stops answering; the
// server cancels and finishes running calls before it closes the socket.
#endregion

namespace TimeWarp.Nuru.Daemon;

public sealed class NuruDaemonClient : INuruRouteForwarder
{
  private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

  private static readonly TimeSpan PingTimeout = TimeSpan.FromSeconds(5);

  private readonly NuruDaemonOptions Options;

  public NuruDaemonClient(NuruDaemonOptions? options = null)
  {
    Options = options?.Clone() ?? new NuruDaemonOptions();
  }

  public string ResolveSocketPath(NuruApp app) => Options.ResolveSocketPath(app);

  public async Task<NuruForwardResult?> ForwardAsync(NuruApp app, NuruForwardRequest request, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(app);
    ArgumentNullException.ThrowIfNull(request);

    if (request.Mode == NuruForwardMode.Never || NuruDaemonServer.IsServing(app))
      return null;

    string socketPath = Options.ResolveSocketPath(app);
    bool mayStart = request.Mode == NuruForwardMode.Require || Options.AutoStart;
    if (NuruDaemonPaths.CheckSocketDirectory(socketPath) is { } unsafeDirectory)
      return request.Mode == NuruForwardMode.Require ? new NuruForwardResult(1, "", unsafeDirectory + "\n") : null;

    NuruDaemonBuild build = NuruDaemonPaths.GetBuild(app);
    string buildId = build.Id;
    NuruDaemonStatus? status = await PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (status is not null && status.BuildId != buildId)
    {
      return mayStart ? new NuruForwardResult(1, "", OtherBuildMessage(app.Capabilities.Name, socketPath, status, build) + "\n") : null;
    }

    if (status is null)
    {
      if (!mayStart)
        return null;

      string? failure = await NuruDaemonLauncher.StartAsync(app, Options, socketPath, build, cancellationToken).ConfigureAwait(false);
      if (failure is not null)
        return request.Mode == NuruForwardMode.Require ? new NuruForwardResult(1, "", failure + "\n") : null;
    }

    byte[] payload = request.Args is { } args
      ? NuruDaemonProtocol.EncodeRunRequest(InlineJsonArguments(args, request.JsonArguments), Environment.CurrentDirectory, buildId)
      : NuruDaemonProtocol.EncodeInvokeRequest(request.Route, request.JsonArguments ?? "{}", Environment.CurrentDirectory, buildId);

    Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (socket is null)
    {
      return request.Mode == NuruForwardMode.Require
        ? new NuruForwardResult(1, "", $"Error: no {app.Capabilities.Name} server answers on {socketPath}.\n")
        : null;
    }

    try
    {
      string line = await ExchangeAsync(socket, payload, cancellationToken).ConfigureAwait(false);
      return NuruDaemonProtocol.DecodeResult(line);
    }
    catch (Exception exception) when (exception is NuruDaemonException or IOException or SocketException or JsonException)
    {
      return new NuruForwardResult(1, "", $"Error: the {app.Capabilities.Name} server failed the call: {exception.Message}\n");
    }
  }

  public Task<NuruDaemonStatus?> PingAsync(NuruApp app, CancellationToken cancellationToken = default) =>
    PingAsync(Options.ResolveSocketPath(app), cancellationToken);

  public Task<bool> StopAsync(NuruApp app, CancellationToken cancellationToken = default) =>
    StopAsync(Options.ResolveSocketPath(app), cancellationToken);

  public async Task<NuruForwardResult> RunAsync(NuruApp app, IReadOnlyList<string> args, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(args);
    byte[] payload = NuruDaemonProtocol.EncodeRunRequest(args, Environment.CurrentDirectory);
    return NuruDaemonProtocol.DecodeResult(await SendAsync(app, payload, cancellationToken).ConfigureAwait(false));
  }

  public async Task<NuruForwardResult> InvokeAsync(NuruApp app, string route, JsonElement arguments, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(route);
    string json = arguments.ValueKind == JsonValueKind.Undefined ? "{}" : arguments.GetRawText();
    byte[] payload = NuruDaemonProtocol.EncodeInvokeRequest(route, json, Environment.CurrentDirectory);
    return NuruDaemonProtocol.DecodeResult(await SendAsync(app, payload, cancellationToken).ConfigureAwait(false));
  }

  internal static string[] InlineJsonArguments(IReadOnlyList<string> args, string? json)
  {
    string[] result = [.. args];
    if (json is null)
      return result;

    for (int i = 0; i < result.Length - 1; i++)
    {
      if (result[i] == "--")
        break;

      if (result[i] == "--json-args")
      {
        result[i + 1] = json;
        break;
      }
    }

    return result;
  }

  internal static string OtherBuildMessage(string name, string socketPath, NuruDaemonStatus status, NuruDaemonBuild build) =>
    $"Error: the {name} server on {socketPath} (pid {status.ProcessId.ToString(CultureInfo.InvariantCulture)}) is another build ({status.DescribeBuild()}); "
    + $"this is {build.Describe()}. It was left running; stop it with 'serve --stop', or give each build its own socket.";

  internal static async Task<NuruDaemonStatus?> PingAsync(string socketPath, CancellationToken cancellationToken)
  {
    Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (socket is null)
      return null;

    using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(PingTimeout);
    try
    {
      string line = await ExchangeAsync(socket, NuruDaemonProtocol.EncodeSimpleRequest(NuruDaemonOperations.Ping), timeout.Token).ConfigureAwait(false);
      return NuruDaemonProtocol.DecodeStatus(line);
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return null;
    }
    catch (Exception exception) when (exception is NuruDaemonException or IOException or SocketException or JsonException)
    {
      return null;
    }
  }

  internal static async Task<bool> StopAsync(string socketPath, CancellationToken cancellationToken)
  {
    Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (socket is null)
      return false;

    try
    {
      string line = await ExchangeAsync(socket, NuruDaemonProtocol.EncodeSimpleRequest(NuruDaemonOperations.Stop), cancellationToken).ConfigureAwait(false);
      NuruDaemonProtocol.DecodeOk(line);
    }
    catch (Exception exception) when (exception is NuruDaemonException or IOException or SocketException or JsonException)
    {
    }

    long deadline = Environment.TickCount64 + 10_000;
    while (Environment.TickCount64 < deadline)
    {
      if (await PingAsync(socketPath, cancellationToken).ConfigureAwait(false) is null)
        break;
      await Task.Delay(50, cancellationToken).ConfigureAwait(false);
    }

    return true;
  }

  private async Task<string> SendAsync(NuruApp app, byte[] payload, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(app);
    string socketPath = Options.ResolveSocketPath(app);
    Socket socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false)
      ?? throw new NuruDaemonException($"No {app.Capabilities.Name} server answers on {socketPath}.");
    return await ExchangeAsync(socket, payload, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<Socket?> TryConnectAsync(string socketPath, CancellationToken cancellationToken)
  {
    if (!File.Exists(socketPath) || NuruDaemonPaths.CheckSocketDirectory(socketPath) is not null)
      return null;

    Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    try
    {
      await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), cancellationToken).ConfigureAwait(false);
      return socket;
    }
    catch (SocketException)
    {
      socket.Dispose();
      return null;
    }
  }

  private static async Task<string> ExchangeAsync(Socket socket, byte[] payload, CancellationToken cancellationToken)
  {
    NetworkStream stream = new(socket, ownsSocket: true);
    await using (stream.ConfigureAwait(false))
    {
      await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
      await stream.FlushAsync(cancellationToken).ConfigureAwait(false);

      using StreamReader reader = new(stream, Utf8NoBom, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
      return await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)
        ?? throw new NuruDaemonException("The server closed the connection before it answered.");
    }
  }
}
