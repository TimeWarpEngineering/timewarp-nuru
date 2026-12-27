#region Purpose
// The Session nested class of NuruDaemonServer: one run of the accept loop and the idle timer.
#endregion

#region Design
// The runtime rules for a call (own terminal, directory, exit code, exclusive gate, cancellation on
// disconnect, error mapping) are written in the Design region of nuru-daemon-server.cs.
// Count connections before reading so idle shutdown cannot cancel a partial request. If idle wins,
// drain the late request before replying so closing the socket cannot reset unread data.
// Unlink under the server lock before draining the listen queue. Pending writers get one second to finish the line.
#endregion

namespace TimeWarp.Nuru.Daemon;

public static partial class NuruDaemonServer
{
  private sealed class Session(NuruApp nuruApp, NuruDaemonOptions nuruDaemonOptions, string socketPath, NuruDaemonBuild nuruDaemonBuild, Socket listenerSocket, CancellationTokenSource stoppingCancellationTokenSource)
  {
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Task, byte> Handlers = new();
    private readonly NuruCallRunner NuruCallRunner = new(nuruApp, captureConsole: true, nuruDaemonOptions.ExclusiveCalls, propagateCancellation: false);
    private long LastActivity = Environment.TickCount64;
    private readonly Lock ActivityLock = new();
    private int ActiveConnections;
    private bool IdleStopping;

    public async Task RunAsync()
    {
      Task idle = WatchIdleAsync();
      try
      {
        while (!stoppingCancellationTokenSource.IsCancellationRequested)
        {
          Socket clientSocket;
          try
          {
            clientSocket = await listenerSocket.AcceptAsync(stoppingCancellationTokenSource.Token).ConfigureAwait(false);
          }
          catch (OperationCanceledException)
          {
            break;
          }
          catch (SocketException)
          {
            await Task.Delay(50, CancellationToken.None).ConfigureAwait(false);
            continue;
          }

          TrackConnection(clientSocket);
        }
      }
      finally
      {
        await stoppingCancellationTokenSource.CancelAsync().ConfigureAwait(false);
        TryDelete(socketPath);
        while (listenerSocket.Poll(0, SelectMode.SelectRead))
        {
          try
          {
            TrackConnection(await listenerSocket.AcceptAsync().ConfigureAwait(false));
          }
          catch (SocketException)
          {
            break;
          }
        }

        listenerSocket.Close();
        await Task.WhenAll([idle, .. Handlers.Keys]).ConfigureAwait(false);
      }
    }

    private void TrackConnection(Socket clientSocket)
    {
      bool stopping;
      lock (ActivityLock)
      {
        stopping = IdleStopping || stoppingCancellationTokenSource.IsCancellationRequested;
        ActiveConnections++;
      }

      Task handler = HandleAsync(clientSocket, stopping);
      Handlers.TryAdd(handler, 0);
      _ = handler.ContinueWith(t => Handlers.TryRemove(t, out _), TaskScheduler.Default);
    }

    private async Task WatchIdleAsync()
    {
      TimeSpan timeout = nuruDaemonOptions.IdleTimeout;
      if (timeout <= TimeSpan.Zero)
        return;

      TimeSpan interval = timeout < TimeSpan.FromSeconds(4) ? timeout / 4 : TimeSpan.FromSeconds(1);
      using PeriodicTimer periodicTimer = new(interval);
      try
      {
        while (await periodicTimer.WaitForNextTickAsync(stoppingCancellationTokenSource.Token).ConfigureAwait(false))
        {
          lock (ActivityLock)
          {
            if (ActiveConnections != 0 || Environment.TickCount64 - LastActivity < timeout.TotalMilliseconds)
              continue;

            IdleStopping = true;
          }

          await stoppingCancellationTokenSource.CancelAsync().ConfigureAwait(false);
          return;
        }
      }
      catch (OperationCanceledException)
      {
      }
    }

    private async Task HandleAsync(Socket clientSocket, bool stopping)
    {
      try
      {
        NetworkStream networkStream = new(clientSocket, ownsSocket: false);
        await using (networkStream.ConfigureAwait(false))
        {
          await HandleAsync(networkStream, stopping).ConfigureAwait(false);
        }
      }
      catch (Exception exception) when (exception is OperationCanceledException or IOException or SocketException)
      {
      }
      finally
      {
        clientSocket.Dispose();
        lock (ActivityLock)
          ActiveConnections--;
      }
    }

    private async Task HandleAsync(NetworkStream networkStream, bool stopping)
    {
      using StreamReader streamReader = new(networkStream, NoBomUTF8Encoding, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);

      using CancellationTokenSource readTimeoutCancellationTokenSource = new(TimeSpan.FromSeconds(30));
      using CancellationTokenRegistration cancellationTokenRegistration = stoppingCancellationTokenSource.Token.Register(
        () => readTimeoutCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(1)));
      string? line;
      try
      {
        line = await streamReader.ReadLineAsync(readTimeoutCancellationTokenSource.Token).ConfigureAwait(false);
      }
      catch (OperationCanceledException) when (stoppingCancellationTokenSource.IsCancellationRequested)
      {
        line = "";
      }

      if (line is null)
        return;

      byte[] response;
      try
      {
        response = stopping || stoppingCancellationTokenSource.IsCancellationRequested
          ? NuruDaemonProtocol.EncodeError(NuruDaemonProtocol.Stopping, notStarted: true)
          : await RespondAsync(line, streamReader).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is not OutOfMemoryException)
      {
        response = NuruDaemonProtocol.EncodeError(exception.Message);
      }

      await networkStream.WriteAsync(response, CancellationToken.None).ConfigureAwait(false);
      await networkStream.FlushAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private async Task<byte[]> RespondAsync(string line, StreamReader streamReader)
    {
      NuruDaemonRequest? nuruDaemonRequest = NuruDaemonProtocol.DecodeRequest(line, out string? error);
      if (nuruDaemonRequest is null)
        return NuruDaemonProtocol.EncodeError(error ?? "Invalid request.");

      switch (nuruDaemonRequest.Operation)
      {
        case NuruDaemonOperations.Ping:
          CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;
          return NuruDaemonProtocol.EncodeStatus(new NuruDaemonStatus(
            catalogCapabilitiesResponse.Name, catalogCapabilitiesResponse.Version, nuruDaemonBuild.Id, Environment.ProcessId, socketPath, nuruDaemonBuild.EntryPath, nuruDaemonBuild.WriteTime));

        case NuruDaemonOperations.Stop:
          await stoppingCancellationTokenSource.CancelAsync().ConfigureAwait(false);
          return NuruDaemonProtocol.EncodeOk();

        case NuruDaemonOperations.Run or NuruDaemonOperations.Invoke when nuruDaemonRequest.BuildId is not null && nuruDaemonRequest.BuildId != nuruDaemonBuild.Id:
          return NuruDaemonProtocol.EncodeError(
            $"This {nuruApp.CapabilitiesResponse.Name} server (pid {Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}) is a different build of the app ({nuruDaemonBuild.Describe()}); stop it with 'serve --stop'.", notStarted: true);

        case NuruDaemonOperations.Run when nuruDaemonRequest.Args is not null:
        case NuruDaemonOperations.Invoke when nuruDaemonRequest.Route is not null:
          try
          {
            using CancellationTokenSource callCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingCancellationTokenSource.Token);
            using CancellationTokenSource watchCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingCancellationTokenSource.Token);
#pragma warning disable CA2025 // The finally block below awaits the watcher before 'call' and 'watch' are disposed.
            Task disconnect = CancelOnDisconnectAsync(streamReader, callCancellationTokenSource, watchCancellationTokenSource.Token);
#pragma warning restore CA2025
            NuruForwardResult nuruForwardResult;
            try
            {
              nuruForwardResult = nuruDaemonRequest.Operation == NuruDaemonOperations.Run
                ? await NuruCallRunner.RunArgsAsync(nuruDaemonRequest.Args!, nuruDaemonRequest.WorkingDirectory, callCancellationTokenSource.Token).ConfigureAwait(false)
                : await InvokeAsync(nuruDaemonRequest.Route!, nuruDaemonRequest.Arguments, nuruDaemonRequest.WorkingDirectory, callCancellationTokenSource.Token).ConfigureAwait(false);
            }
            finally
            {
              await watchCancellationTokenSource.CancelAsync().ConfigureAwait(false);
              await disconnect.ConfigureAwait(false);
            }

            return NuruDaemonProtocol.EncodeResult(nuruForwardResult);
          }
          finally
          {
            lock (ActivityLock)
              LastActivity = Environment.TickCount64;
          }

        default:
          return NuruDaemonProtocol.EncodeError($"Unknown or incomplete request '{nuruDaemonRequest.Operation}'.");
      }
    }

    private static async Task CancelOnDisconnectAsync(StreamReader streamReader, CancellationTokenSource callCancellationTokenSource, CancellationToken watchCancellationToken)
    {
      char[] buffer = new char[1];
      try
      {
        int read = await streamReader.ReadAsync(buffer, watchCancellationToken).ConfigureAwait(false);
        if (read == 0)
          await callCancellationTokenSource.CancelAsync().ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or IOException or SocketException)
      {
        _ = exception;
      }
    }

    private async Task<NuruForwardResult> InvokeAsync(string route, string? argumentsJson, string? workingDirectory, CancellationToken cancellationToken)
    {
      using JsonDocument argumentsJsonDocument = JsonDocument.Parse(argumentsJson ?? "{}");
      return await NuruCallRunner.InvokeAsync(route, argumentsJsonDocument.RootElement, workingDirectory, cancellationToken).ConfigureAwait(false);
    }
  }
}
