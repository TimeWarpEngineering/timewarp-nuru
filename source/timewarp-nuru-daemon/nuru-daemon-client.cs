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
// AutoStart asks to start one. A failed connect before sending and a stopping refusal both mean the
// handler never started. Auto runs locally unless AutoStart or
// --daemon requests one more probe and start attempt. A lost reply is never retried because the
// handler may already have run. --json-args values are inlined so the server never reads this process's stdin or resolves
// @path itself, and the client's directory travels with the call. ForwardAsync never forwards when
// this process is itself the server (it runs every route itself). TryConnectAsync refuses a socket in
// a directory other users can write, since the file may belong to someone else's server. PingAsync
// treats a server that does not answer within its timeout as unusable, because a live server answers
// ping without waiting for calls. StopAsync ignores a failure while the stop is answered (the server
// may stop mid-reply or may not be one we understand) and waits until the socket stops answering; the
// listener closes before running calls finish. A server that keeps answering is reported separately.
#endregion

namespace TimeWarp.Nuru.Daemon;

public enum NuruDaemonStopResult
{
  NotRunning,
  Stopped,
  StillAnswering
}

public sealed class NuruDaemonClient : INuruRouteForwarder
{
  private static readonly UTF8Encoding NoBomUTF8Encoding = new(encoderShouldEmitUTF8Identifier: false);

  private static readonly TimeSpan PingTimeout = TimeSpan.FromSeconds(5);

  private readonly NuruDaemonOptions NuruDaemonOptions;

  public NuruDaemonClient(NuruDaemonOptions? nuruDaemonOptions = null)
  {
    NuruDaemonOptions = nuruDaemonOptions?.Clone() ?? new NuruDaemonOptions();
  }

  public string ResolveSocketPath(NuruApp nuruApp) => NuruDaemonOptions.ResolveSocketPath(nuruApp);

  public async Task<NuruForwardResult> ForwardAsync(NuruApp nuruApp, NuruForwardRequest nuruForwardRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    ArgumentNullException.ThrowIfNull(nuruForwardRequest);

    if (nuruForwardRequest.NuruForwardMode == NuruForwardMode.Never || NuruDaemonServer.IsServing(nuruApp))
      return NuruForwardResult.RunHere();

    string socketPath = NuruDaemonOptions.ResolveSocketPath(nuruApp);
    bool mayStart = nuruForwardRequest.NuruForwardMode == NuruForwardMode.Require || NuruDaemonOptions.AutoStart;
    if (NuruDaemonPaths.CheckSocketDirectory(socketPath) is { } unsafeDirectory)
      return nuruForwardRequest.NuruForwardMode == NuruForwardMode.Require ? NuruForwardResult.NotStarted(unsafeDirectory + "\n") : NuruForwardResult.RunHere();

    NuruDaemonBuild nuruDaemonBuild = NuruDaemonPaths.GetBuild(nuruApp);
    string buildId = nuruDaemonBuild.Id;
    byte[] payload = nuruForwardRequest.Args is { } args
      ? NuruDaemonProtocol.EncodeRunRequest(InlineJsonArguments(args, nuruForwardRequest.JsonArguments), Environment.CurrentDirectory, buildId)
      : NuruDaemonProtocol.EncodeInvokeRequest(nuruForwardRequest.Route, nuruForwardRequest.JsonArguments ?? "{}", Environment.CurrentDirectory, buildId);

    string? retryReason = null;
    NuruForwardResult Unavailable(string message)
    {
      if (nuruForwardRequest.NuruForwardMode != NuruForwardMode.Require)
        return NuruForwardResult.RunHere();

      if (retryReason is null)
        return NuruForwardResult.NotStarted(message + "\n");

      const string Prefix = "Error: ";
      string detail = message.StartsWith(Prefix, StringComparison.Ordinal) ? message[Prefix.Length..] : message;
      return NuruForwardResult.NotStarted($"Error: the {nuruApp.CapabilitiesResponse.Name} server {retryReason}. {detail}\n");
    }

    while (true)
    {
      NuruDaemonStatus? nuruDaemonStatus = await PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
      if (nuruDaemonStatus is not null && nuruDaemonStatus.BuildId != buildId)
      {
        return mayStart ? NuruForwardResult.NotStarted(OtherBuildMessage(nuruApp.CapabilitiesResponse.Name, socketPath, nuruDaemonStatus, nuruDaemonBuild) + "\n") : NuruForwardResult.RunHere();
      }

      if (nuruDaemonStatus is null)
      {
        if (!mayStart)
          return NuruForwardResult.RunHere();

        string? failure = await NuruDaemonLauncher.StartAsync(nuruApp, NuruDaemonOptions, socketPath, nuruDaemonBuild, cancellationToken).ConfigureAwait(false);
        if (failure is not null)
          return Unavailable(failure);
      }

      Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
      if (socket is null)
      {
        if (!mayStart || retryReason is not null)
          return Unavailable($"Error: no {nuruApp.CapabilitiesResponse.Name} server answers on {socketPath}.");

        retryReason = "became unreachable before the call was sent";
        continue;
      }

      try
      {
        string line = await ExchangeAsync(socket, payload, cancellationToken).ConfigureAwait(false);
        NuruForwardResult nuruForwardResult = NuruDaemonProtocol.DecodeResult(line, out bool stopping);
        if (nuruForwardResult.NuruForwardOutcome != NuruForwardOutcome.NotStarted)
          return nuruForwardResult;
        if (!mayStart)
          return NuruForwardResult.RunHere();
        if (!stopping)
          return nuruForwardResult;
        if (retryReason is not null)
          return Unavailable("The replacement server also refused the call.");

        retryReason = "was shutting down";
      }
      catch (Exception exception) when (exception is NuruDaemonException or IOException or SocketException or JsonException)
      {
        return NuruForwardResult.LostAfterSending($"Error: the {nuruApp.CapabilitiesResponse.Name} server may have run the call but its result was lost: {exception.Message}\n");
      }
    }
  }

  public Task<NuruDaemonStatus?> PingAsync(NuruApp nuruApp, CancellationToken cancellationToken = default) =>
    PingAsync(NuruDaemonOptions.ResolveSocketPath(nuruApp), cancellationToken);

  public Task<NuruDaemonStopResult> StopAsync(NuruApp nuruApp, CancellationToken cancellationToken = default) =>
    StopAsync(NuruDaemonOptions.ResolveSocketPath(nuruApp), cancellationToken);

  public async Task<NuruForwardResult> RunAsync(NuruApp nuruApp, IReadOnlyList<string> args, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(args);
    byte[] payload = NuruDaemonProtocol.EncodeRunRequest(args, Environment.CurrentDirectory);
    return NuruDaemonProtocol.DecodeResult(await SendAsync(nuruApp, payload, cancellationToken).ConfigureAwait(false));
  }

  public async Task<NuruForwardResult> InvokeAsync(NuruApp nuruApp, string route, JsonElement arguments, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(route);
    string json = arguments.ValueKind == JsonValueKind.Undefined ? "{}" : arguments.GetRawText();
    byte[] payload = NuruDaemonProtocol.EncodeInvokeRequest(route, json, Environment.CurrentDirectory);
    return NuruDaemonProtocol.DecodeResult(await SendAsync(nuruApp, payload, cancellationToken).ConfigureAwait(false));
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

  internal static string OtherBuildMessage(string name, string socketPath, NuruDaemonStatus nuruDaemonStatus, NuruDaemonBuild nuruDaemonBuild) =>
    $"Error: the {name} server on {socketPath} (pid {nuruDaemonStatus.ProcessId.ToString(CultureInfo.InvariantCulture)}) is another build ({nuruDaemonStatus.DescribeBuild()}); "
    + $"this is {nuruDaemonBuild.Describe()}. It was left running; stop it with 'serve --stop', or give each build its own socket.";

  internal static async Task<NuruDaemonStatus?> PingAsync(string socketPath, CancellationToken cancellationToken)
  {
    Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (socket is null)
      return null;

    using CancellationTokenSource timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(PingTimeout);
    try
    {
      string line = await ExchangeAsync(socket, NuruDaemonProtocol.EncodeSimpleRequest(NuruDaemonOperations.Ping), timeoutCancellationTokenSource.Token).ConfigureAwait(false);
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

  internal static async Task<NuruDaemonStopResult> StopAsync(string socketPath, CancellationToken cancellationToken)
  {
    Socket? socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false);
    if (socket is null)
      return NuruDaemonStopResult.NotRunning;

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
        return NuruDaemonStopResult.Stopped;
      await Task.Delay(50, cancellationToken).ConfigureAwait(false);
    }

    return NuruDaemonStopResult.StillAnswering;
  }

  private async Task<string> SendAsync(NuruApp nuruApp, byte[] payload, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    string socketPath = NuruDaemonOptions.ResolveSocketPath(nuruApp);
    Socket socket = await TryConnectAsync(socketPath, cancellationToken).ConfigureAwait(false)
      ?? throw new NuruDaemonException($"No {nuruApp.CapabilitiesResponse.Name} server answers on {socketPath}.");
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
    NetworkStream networkStream = new(socket, ownsSocket: true);
    await using (networkStream.ConfigureAwait(false))
    {
      await networkStream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
      await networkStream.FlushAsync(cancellationToken).ConfigureAwait(false);

      using StreamReader streamReader = new(networkStream, NoBomUTF8Encoding, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
      return await streamReader.ReadLineAsync(cancellationToken).ConfigureAwait(false)
        ?? throw new NuruDaemonException("The server closed the connection before it answered.");
    }
  }
}
