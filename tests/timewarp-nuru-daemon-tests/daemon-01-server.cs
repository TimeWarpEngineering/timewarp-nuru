#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins TimeWarp.Nuru.Daemon (task 508-005) over a real Unix domain socket in this process: ping, argv and binder
// runs, exit codes, cancellation, stop, idle shutdown, one server per socket, and socket path safety; a client
// from another build never stops a server and the default socket is per build (task 508-017).
#endregion

#region Design
// The default terminal is used (no UseTerminal): the server captures what routes write through it.
// A served call reports its own exit code, because Environment.ExitCode is process-wide.
// The socket directory comes from CreateTempSubdirectory, which makes a 0700 directory as the server requires.
// The build identity a person can read is the entry file and its write time.
// A parse failure on the server gives the CLI's own message and exit code. The client's directory travels with the call.
// A bind error is exit 1 with exactly the message TryBind (and --json-args) gives.
// An abandoned handler is cancelled and the next call runs.
// With no server and no auto-start the caller runs the route; --no-daemon never forwards; the served app runs its
// routes itself even with --daemon.
// The forwarding instance is built inline: a second app in the shared method used only with ForwardAsync got no catalog.
// When the CLI reads '-' from its own stdin, the server gets the object text, never '-'.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.Server
{
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TimeWarp.Nuru.Daemon;

[TestTag("Daemon")]
public class DaemonServerTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonServerTests>();

  private static NuruApp CreateServedApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("dm-app")
      .Map("dm-add {x:int} {y:int}").WithHandler((int x, int y) => x + y).AsQuery().Done()
#pragma warning disable RS0030 // The handler writes to stderr directly, as a CLI handler may.
      .Map("dm-fail {code:int}").WithHandler((int code) =>
      {
        Console.Error.WriteLine("dm failing");
        NuruCallContext.CurrentExitCode = code;
      }).AsCommand().Done()
#pragma warning restore RS0030
      .Map("dm-wait").WithHandler(async (CancellationToken cancellationToken) =>
      {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return "never";
      }).AsCommand().Done()
      .Map("dm-cwd").WithHandler(() => NuruCallContext.CurrentDirectory).AsQuery().Done()
      .Map("dm-hold").WithHandler(async (CancellationToken cancellationToken) =>
      {
        await CcRendezvous.CurrentCcRendezvous.EnterAsync("hold", cancellationToken);
        return "held";
      }).AsCommand().Done()
      .Build();
    return nuruApp;
  }

  private static NuruDaemonOptions CreateOptions(TimeSpan? idleTimeout = null) => new()
  {
    SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-dm-").FullName, "dm.sock"),
    IdleTimeout = idleTimeout ?? TimeSpan.Zero
  };

  private static async Task<(Task<int> Server, CancellationTokenSource Stop)> StartAsync(NuruApp nuruApp, NuruDaemonOptions nuruDaemonOptions)
  {
    CancellationTokenSource stopCancellationTokenSource = new();
    Task<int> server = Task.Run(() => NuruDaemonServer.RunAsync(nuruApp, nuruDaemonOptions, stopCancellationTokenSource.Token));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    for (int i = 0; i < 100 && await nuruDaemonClient.PingAsync(nuruApp) is null; i++)
      await Task.Delay(50);
    return (server, stopCancellationTokenSource);
  }

  private static async Task StopAsync(Task<int> server, CancellationTokenSource stopCancellationTokenSource)
  {
    await stopCancellationTokenSource.CancelAsync();
    (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    stopCancellationTokenSource.Dispose();
  }

  public static async Task Should_report_itself_on_ping()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonStatus? nuruDaemonStatus = await new NuruDaemonClient(nuruDaemonOptions).PingAsync(nuruApp);
      nuruDaemonStatus.ShouldNotBeNull();
      nuruDaemonStatus.Name.ShouldBe("dm-app");
      nuruDaemonStatus.ProcessId.ShouldBe(Environment.ProcessId);
      nuruDaemonStatus.BuildId.ShouldBe(NuruDaemonPaths.GetBuildId(nuruApp));
      nuruDaemonStatus.SocketPath.ShouldBe(Path.GetFullPath(nuruDaemonOptions.SocketPath!));
      nuruDaemonStatus.EntryPath.ShouldNotBeNullOrEmpty();
      nuruDaemonStatus.BuildId.ShouldContain(nuruDaemonStatus.EntryPath);
      nuruDaemonStatus.WriteTime.ShouldEndWith("Z");
      nuruDaemonStatus.DescribeBuild().ShouldContain(nuruDaemonStatus.EntryPath);
      NuruDaemonServer.IsServing(nuruApp).ShouldBeTrue();
      if (!OperatingSystem.IsWindows())
        File.GetUnixFileMode(nuruDaemonOptions.SocketPath!).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }

    NuruDaemonServer.IsServing(nuruApp).ShouldBeFalse();
    File.Exists(nuruDaemonOptions.SocketPath).ShouldBeFalse();
  }

  public static async Task Should_run_argv_and_return_output_and_exit_code()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      NuruForwardResult addNuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dm-add", "2", "3"]);
      addNuruForwardResult.ExitCode.ShouldBe(0);
      addNuruForwardResult.Output.TrimEnd().ShouldBe("5");
      addNuruForwardResult.ErrorOutput.ShouldBeEmpty();

      NuruForwardResult failNuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dm-fail", "3"]);
      failNuruForwardResult.ExitCode.ShouldBe(3);
      failNuruForwardResult.ErrorOutput.ShouldContain("dm failing");

      NuruForwardResult unknownNuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dm-nope"]);
      unknownNuruForwardResult.ExitCode.ShouldBe(1);
      unknownNuruForwardResult.ErrorOutput.ShouldContain("Unknown command");

      NuruForwardResult cwdNuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dm-cwd"]);
      cwdNuruForwardResult.Output.TrimEnd().ShouldBe(Environment.CurrentDirectory);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_bind_invoke_and_render_json_arguments()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      using JsonDocument goodJsonDocument = JsonDocument.Parse("""{"x":4,"y":5}""");
      NuruForwardResult addNuruForwardResult = await nuruDaemonClient.InvokeAsync(nuruApp, "dm-add {x:int} {y:int}", goodJsonDocument.RootElement);
      addNuruForwardResult.ExitCode.ShouldBe(0);
      addNuruForwardResult.RenderedOutput.TrimEnd().ShouldBe("9");
      addNuruForwardResult.Output.ShouldBeEmpty();

      using JsonDocument badJsonDocument = JsonDocument.Parse("""{"x":4,"y":5,"z":6}""");
      nuruApp.TryBind("dm-add {x:int} {y:int}", badJsonDocument.RootElement, out _, out NuruBindError? expectedNuruBindError).ShouldBeFalse();
      NuruForwardResult unknownKeyNuruForwardResult = await nuruDaemonClient.InvokeAsync(nuruApp, "dm-add {x:int} {y:int}", badJsonDocument.RootElement);
      unknownKeyNuruForwardResult.ExitCode.ShouldBe(1);
      unknownKeyNuruForwardResult.ErrorOutput.TrimEnd().ShouldBe(expectedNuruBindError!.Message);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_cancel_the_call_when_the_client_disconnects()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      using (CancellationTokenSource giveUpCancellationTokenSource = new(TimeSpan.FromMilliseconds(500)))
      {
        await Should.ThrowAsync<OperationCanceledException>(() => nuruDaemonClient.RunAsync(nuruApp, ["dm-wait"], giveUpCancellationTokenSource.Token));
      }

      using CancellationTokenSource limitCancellationTokenSource = new(TimeSpan.FromSeconds(10));
      NuruForwardResult addNuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dm-add", "1", "1"], limitCancellationTokenSource.Token);
      addNuruForwardResult.Output.TrimEnd().ShouldBe("2");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_stop_on_request_and_remove_the_socket()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    using (stopCancellationTokenSource)
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      (await nuruDaemonClient.StopAsync(nuruApp)).ShouldBe(NuruDaemonStopResult.Stopped);
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
      File.Exists(nuruDaemonOptions.SocketPath).ShouldBeFalse();
      (await nuruDaemonClient.PingAsync(nuruApp)).ShouldBeNull();
      (await nuruDaemonClient.StopAsync(nuruApp)).ShouldBe(NuruDaemonStopResult.NotRunning);
      await Should.ThrowAsync<NuruDaemonException>(() => nuruDaemonClient.RunAsync(nuruApp, ["dm-add", "1", "1"]));
    }
  }

  private static async Task<string> SendRawAsync(string socketPath, string line, int delayMilliseconds = 0)
  {
    using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath));
    await using NetworkStream networkStream = new(socket);
    await networkStream.WriteAsync(Encoding.UTF8.GetBytes(line));
    await Task.Delay(delayMilliseconds);
    await networkStream.WriteAsync("\n"u8.ToArray());
    using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
    return await streamReader.ReadLineAsync() ?? "";
  }

  public static async Task Should_finish_connections_that_span_the_idle_timeout()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions(TimeSpan.FromMilliseconds(250));
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      string path = nuruDaemonOptions.SocketPath!;
      foreach (string invalid in new[] { """{"v":"1","op":"ping"}""", """{"v":1,"op":"run","args":[42]}""" })
        (await SendRawAsync(path, invalid)).ShouldContain("\"ok\":false");

      for (int i = 0; i < 5; i++)
      {
        string reply = await SendRawAsync(path, """{"v":1,"op":"run","args":["dm-add","1","2"]}""", 300);
        reply.ShouldContain("\"exitCode\":0");
        reply.ShouldContain("\"stdout\":\"3");
      }

      (await server.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBe(0);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_answer_every_connected_client_across_idle_shutdown()
  {
    NuruApp nuruApp = CreateServedApp();
    for (int i = 0; i < 10; i++)
    {
      NuruDaemonOptions nuruDaemonOptions = CreateOptions(TimeSpan.FromMilliseconds(100));
      (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
      try
      {
        using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(5));
        UnixDomainSocketEndPoint unixDomainSocketEndPoint = new(nuruDaemonOptions.SocketPath!);
        Task<int>[] clients = [.. Enumerable.Range(0, 4).Select(_ => PingUntilClosedAsync(unixDomainSocketEndPoint, timeoutCancellationTokenSource.Token))];
        int[] counts = await Task.WhenAll(clients);
        counts.Sum().ShouldBeGreaterThan(0);
        (await server.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBe(0);
      }
      finally
      {
        await StopAsync(server, stopCancellationTokenSource);
      }
    }
  }

  private static async Task<int> PingUntilClosedAsync(UnixDomainSocketEndPoint unixDomainSocketEndPoint, CancellationToken cancellationToken)
  {
    int count = 0;
    while (true)
    {
      using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
      try
      {
        await socket.ConnectAsync(unixDomainSocketEndPoint, cancellationToken);
      }
      catch (SocketException)
      {
        return count;
      }

      await using NetworkStream networkStream = new(socket);
      await networkStream.WriteAsync("{\"v\":1,\"op\":\"ping\"}\n"u8.ToArray(), cancellationToken);
      using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
      string? line = await streamReader.ReadLineAsync(cancellationToken);
      line.ShouldNotBeNull();
      using JsonDocument jsonDocument = JsonDocument.Parse(line!);
      JsonElement root = jsonDocument.RootElement;
      if (!root.GetProperty("ok").GetBoolean())
      {
        root.GetProperty("error").GetString().ShouldBe("stopping");
        root.GetProperty("notStarted").GetBoolean().ShouldBeTrue();
      }

      count++;
      if (count % 16 == 0)
        await Task.Delay(1, cancellationToken);
    }
  }

  public static async Task Should_refuse_a_partial_request_on_explicit_stop()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
      await socket.ConnectAsync(new UnixDomainSocketEndPoint(nuruDaemonOptions.SocketPath!));
      await using NetworkStream networkStream = new(socket);
      await networkStream.WriteAsync("{"u8.ToArray());
      (await SendRawAsync(nuruDaemonOptions.SocketPath!, """{"v":1,"op":"stop"}""")).ShouldContain("\"ok\":true");
      using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
      string? reply = await streamReader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5));
      reply.ShouldNotBeNull();
      reply!.ShouldContain("\"error\":\"stopping\"");
      reply.ShouldContain("\"notStarted\":true");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_stop_after_the_idle_timeout()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions(TimeSpan.FromSeconds(1));
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    using (stopCancellationTokenSource)
    {
      (await new NuruDaemonClient(nuruDaemonOptions).RunAsync(nuruApp, ["dm-add", "1", "2"])).ExitCode.ShouldBe(0);
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
      File.Exists(nuruDaemonOptions.SocketPath).ShouldBeFalse();
    }
  }

  public static async Task Should_refuse_a_second_server_on_the_same_socket()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      using TestTerminal testTerminal = new();
      NuruApp secondNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .WithName("dm-app")
        .Map("dm-other").WithHandler(() => "other").AsQuery().Done()
        .Build();
      (await NuruDaemonServer.RunAsync(secondNuruApp, nuruDaemonOptions)).ShouldBe(1);
      testTerminal.ErrorOutput.ShouldContain("already running");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_run_locally_when_forwarding_is_not_possible()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Auto);

    (await nuruDaemonClient.ForwardAsync(nuruApp, nuruForwardRequest, CancellationToken.None)).NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);

    NuruForwardRequest neverNuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Never);
    (await nuruDaemonClient.ForwardAsync(nuruApp, neverNuruForwardRequest, CancellationToken.None)).NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);

    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruForwardRequest requireNuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Require);
      (await nuruDaemonClient.ForwardAsync(nuruApp, requireNuruForwardRequest, CancellationToken.None)).NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);

      NuruApp otherNuruApp = NuruApp.CreateBuilder()
        .WithName("dm-app")
        .Map("dm-add {x:int} {y:int}").WithHandler((int x, int y) => x + y).AsQuery().Done()
        .Build();
      NuruForwardResult forwardedNuruForwardResult = await nuruDaemonClient.ForwardAsync(otherNuruApp, nuruForwardRequest, CancellationToken.None);
      forwardedNuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.Completed);
      forwardedNuruForwardResult.Output.TrimEnd().ShouldBe("3");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_inline_resolved_json_args_when_forwarding()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruApp clientNuruApp = CreateServedApp();
      NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs(
        "dm-add {x:int} {y:int}", ["dm-add", "--json-args", "-"], """{"x":20,"y":22}""", NuruForwardMode.Auto);
      NuruForwardResult forwardedNuruForwardResult = await new NuruDaemonClient(nuruDaemonOptions).ForwardAsync(clientNuruApp, nuruForwardRequest, CancellationToken.None);
      forwardedNuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.Completed);
      forwardedNuruForwardResult.ExitCode.ShouldBe(0, forwardedNuruForwardResult.ErrorOutput);
      forwardedNuruForwardResult.Output.TrimEnd().ShouldBe("42");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }
}
}
