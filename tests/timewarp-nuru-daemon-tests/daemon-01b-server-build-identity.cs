#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins the daemon build identity and socket handling (task 508-005, 508-017): lock, another build, status, and socket path safety.
#endregion

#region Design
// The default terminal is used (no UseTerminal): the server captures what routes write through it.
// The helper that builds a second app uses the same name as CreateServedApp, so it is the same build; another name is
// another build id.
// The socket directory comes from CreateTempSubdirectory, which makes a 0700 directory as the server requires.
// A live server holds the lock; if it did not answer the ping the socket must stay as it is. When the lock is released
// (the holder died) the stale file is replaced by this server's socket.
// Another build on the same socket: Auto runs locally, --daemon fails with both builds named.
// The listing covers the default socket only: a server on another build's default socket name is listed (the same app
// stands in for that build), and a fixed socket lists nothing else.
// Socket directory permissions: a missing directory is created 0700; a directory others can use, or a symlink, is
// refused by the server and by the client. Where the per-user profile directory is used there is nothing to check.
// Apps are built inside the loop body, which once got no catalog.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.ServerBuildIdentity
{
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TimeWarp.Nuru.Daemon;

[TestTag("Daemon")]
public class DaemonServerBuildIdentityTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonServerBuildIdentityTests>();

  private static NuruApp CreateServedApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("dm-app")
      .Map("dm-add {x:int} {y:int}").WithHandler((int x, int y) => x + y).AsQuery().Done()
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

  private static NuruApp CreateTerminalApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("dm-app")
      .Map("dm-other").WithHandler(() => "other").AsQuery().Done()
      .Build();
    return nuruApp;
  }

  private static NuruApp CreateOtherBuildApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("dm-other-build")
      .Map("dm-add {x:int} {y:int}").WithHandler((int x, int y) => x + y).AsQuery().Done()
      .Build();
    return nuruApp;
  }

  private static NuruDaemonOptions CreateOptions() => new()
  {
    SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-dm-").FullName, "dm.sock"),
    IdleTimeout = TimeSpan.Zero
  };

  private static async Task<string> SendRawAsync(string socketPath, string line)
  {
    using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath));
    await using NetworkStream networkStream = new(socket);
    await networkStream.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"));
    using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
    return await streamReader.ReadLineAsync() ?? "";
  }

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

  private static async Task ReplyAsync(Socket listenerSocket, string? reply, CancellationToken cancellationToken)
  {
    using Socket socket = await listenerSocket.AcceptAsync(cancellationToken);
    await using NetworkStream networkStream = new(socket);
    using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
    (await streamReader.ReadLineAsync(cancellationToken)).ShouldNotBeNull();
    if (reply is not null)
      await networkStream.WriteAsync(Encoding.UTF8.GetBytes(reply + "\n"), cancellationToken);
  }

  public static async Task Should_distinguish_refusal_lost_reply_and_command_failure()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    using Socket listenerSocket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    listenerSocket.Bind(new UnixDomainSocketEndPoint(nuruDaemonOptions.SocketPath!));
    listenerSocket.Listen();
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(10));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Require);
    string build = JsonEncodedText.Encode(NuruDaemonPaths.GetBuildId(nuruApp)).ToString();
    foreach ((string? reply, NuruForwardOutcome expectedNuruForwardOutcome) in new (string?, NuruForwardOutcome)[]
    {
      ("""{"ok":false,"notStarted":true,"error":"different build"}""", NuruForwardOutcome.NotStarted),
      (null, NuruForwardOutcome.LostAfterSending),
      ("""{"ok":true,"exitCode":1}""", NuruForwardOutcome.Completed)
    })
    {
      Task<NuruForwardResult> call = nuruDaemonClient.ForwardAsync(nuruApp, nuruForwardRequest, timeoutCancellationTokenSource.Token);
      await ReplyAsync(listenerSocket, $$"""{"ok":true,"build":"{{build}}"}""", timeoutCancellationTokenSource.Token);
      await ReplyAsync(listenerSocket, reply, timeoutCancellationTokenSource.Token);
      NuruForwardResult nuruForwardResult = await call;
      nuruForwardResult.NuruForwardOutcome.ShouldBe(expectedNuruForwardOutcome);
      nuruForwardResult.ExitCode.ShouldBe(1);
    }
  }

  public static async Task Should_retry_only_a_safe_shutdown_refusal()
  {
    const string Stopping = """{"ok":false,"notStarted":true,"error":"stopping"}""";
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    using Socket listenerSocket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    listenerSocket.Bind(new UnixDomainSocketEndPoint(nuruDaemonOptions.SocketPath!));
    listenerSocket.Listen();
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(10));
    CancellationToken cancellationToken = timeoutCancellationTokenSource.Token;
    string ping = $$"""{"ok":true,"build":"{{JsonEncodedText.Encode(NuruDaemonPaths.GetBuildId(nuruApp))}}"}""";
    foreach ((NuruForwardMode nuruForwardMode, bool autoStart, string? second, NuruForwardOutcome expectedNuruForwardOutcome) in new (NuruForwardMode, bool, string?, NuruForwardOutcome)[]
    {
      (NuruForwardMode.Auto, false, null, NuruForwardOutcome.RunHere),
      (NuruForwardMode.Auto, true, Stopping, NuruForwardOutcome.RunHere),
      (NuruForwardMode.Require, false, Stopping, NuruForwardOutcome.NotStarted),
      (NuruForwardMode.Auto, true, """{"ok":true,"exitCode":0}""", NuruForwardOutcome.Completed),
      (NuruForwardMode.Require, false, null, NuruForwardOutcome.LostAfterSending)
    })
    {
      nuruDaemonOptions.AutoStart = autoStart;
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, nuruForwardMode);
      Task<NuruForwardResult> call = nuruDaemonClient.ForwardAsync(nuruApp, nuruForwardRequest, cancellationToken);
      await ReplyAsync(listenerSocket, ping, cancellationToken);
      await ReplyAsync(listenerSocket, Stopping, cancellationToken);
      if (autoStart || nuruForwardMode == NuruForwardMode.Require)
      {
        await ReplyAsync(listenerSocket, ping, cancellationToken);
        await ReplyAsync(listenerSocket, second, cancellationToken);
      }

      NuruForwardResult nuruForwardResult = await call;
      nuruForwardResult.NuruForwardOutcome.ShouldBe(expectedNuruForwardOutcome);
      if (expectedNuruForwardOutcome == NuruForwardOutcome.NotStarted)
        nuruForwardResult.ErrorOutput.ShouldContain("dm-app server was shutting down");
    }
  }

  public static async Task Should_report_a_server_that_keeps_answering_stop()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateTerminalApp(testTerminal);
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    using Socket listenerSocket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    listenerSocket.Bind(new UnixDomainSocketEndPoint(nuruDaemonOptions.SocketPath!));
    listenerSocket.Listen();
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(20));
    Task<int> stop = NuruDaemonServer.StopAsync(nuruApp, nuruDaemonOptions, timeoutCancellationTokenSource.Token);
    while (!stop.IsCompleted)
    {
      if (listenerSocket.Poll(0, SelectMode.SelectRead))
        await ReplyAsync(listenerSocket, """{"ok":true}""", timeoutCancellationTokenSource.Token);
      else
        await Task.Delay(5, timeoutCancellationTokenSource.Token);
    }

    (await stop).ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("still answering");
    testTerminal.Output.ShouldNotContain("server stopped");
  }

  public static async Task Should_not_touch_the_socket_while_another_server_holds_the_lock()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    nuruDaemonOptions.StartTimeout = TimeSpan.FromMilliseconds(300);
    string socketPath = nuruDaemonOptions.SocketPath!;
    await File.WriteAllTextAsync(socketPath, "not a socket");

    using TestTerminal testTerminal = new();
    NuruApp secondNuruApp = CreateTerminalApp(testTerminal);
    using (new FileStream(socketPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
    {
      (await NuruDaemonServer.RunAsync(secondNuruApp, nuruDaemonOptions)).ShouldBe(1);
      testTerminal.ErrorOutput.ShouldContain("holds");
      (await File.ReadAllTextAsync(socketPath)).ShouldBe("not a socket");
    }

    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      (await new NuruDaemonClient(nuruDaemonOptions).PingAsync(nuruApp)).ShouldNotBeNull();
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_refuse_a_call_that_names_another_build()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      string socketPath = nuruDaemonOptions.SocketPath!;
      string other = await SendRawAsync(socketPath, """{"v":1,"op":"run","args":["dm-add","1","2"],"cwd":"/","build":"another-build"}""");
      other.ShouldContain("\"ok\":false");
      other.ShouldContain("different build");

      string build = JsonEncodedText.Encode(NuruDaemonPaths.GetBuildId(nuruApp)).ToString();
      string same = await SendRawAsync(socketPath, $$"""{"v":1,"op":"run","args":["dm-add","1","2"],"cwd":"/","build":"{{build}}"}""");
      same.ShouldContain("\"exitCode\":0");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_leave_a_server_from_another_build_running()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruApp otherBuildNuruApp = CreateOtherBuildApp();
      NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Auto);
      (await new NuruDaemonClient(nuruDaemonOptions).ForwardAsync(otherBuildNuruApp, nuruForwardRequest, CancellationToken.None)).NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);
      (await new NuruDaemonClient(nuruDaemonOptions).PingAsync(nuruApp)).ShouldNotBeNull();
      server.IsCompleted.ShouldBeFalse();
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_not_cancel_a_call_in_flight_when_another_build_calls()
  {
    CcRendezvous.CurrentCcRendezvous = new(1);
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      Task<NuruForwardResult> held = nuruDaemonClient.RunAsync(nuruApp, ["dm-hold"]);
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(TimeSpan.FromSeconds(10));

      NuruApp otherBuildNuruApp = CreateOtherBuildApp();
      NuruDaemonClient otherNuruDaemonClient = new(nuruDaemonOptions);
      NuruForwardRequest autoNuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Auto);
      (await otherNuruDaemonClient.ForwardAsync(otherBuildNuruApp, autoNuruForwardRequest, CancellationToken.None)).NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);
      NuruForwardRequest requireNuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Require);
      NuruForwardResult refusedNuruForwardResult = await otherNuruDaemonClient.ForwardAsync(otherBuildNuruApp, requireNuruForwardRequest, CancellationToken.None);
      refusedNuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.NotStarted);
      refusedNuruForwardResult.ExitCode.ShouldBe(1);
      refusedNuruForwardResult.ErrorOutput.ShouldContain("is another build (version");
      refusedNuruForwardResult.ErrorOutput.ShouldContain("; this is version");
      refusedNuruForwardResult.ErrorOutput.ShouldContain("serve --stop");
      refusedNuruForwardResult.ErrorOutput.TrimEnd('\n').ShouldNotContain("\n");

      held.IsCompleted.ShouldBeFalse();
      server.IsCompleted.ShouldBeFalse();
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      NuruForwardResult nuruForwardResult = await held.WaitAsync(TimeSpan.FromSeconds(10));
      nuruForwardResult.ExitCode.ShouldBe(0);
      nuruForwardResult.Output.ShouldContain("held");
      (await nuruDaemonClient.PingAsync(nuruApp)).ShouldNotBeNull();
    }
    finally
    {
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_list_servers_of_other_builds_in_status()
  {
    NuruApp nuruApp = CreateServedApp();
    if (Environment.GetEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable) is not null)
      return;

    NuruDaemonOptions nuruDaemonOptions = new()
    {
      SocketPath = NuruDaemonPaths.GetDefaultSocketPath("dm-app", "dm-another-build"),
      IdleTimeout = TimeSpan.Zero
    };
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      using TestTerminal testTerminal = new();
      (await NuruDaemonServer.StatusAsync(CreateTerminalApp(testTerminal), new NuruDaemonOptions())).ShouldBe(1);
      testTerminal.Output.ShouldContain("dm-app server is not running");
      testTerminal.Output.ShouldContain($"Also serving dm-app: pid {Environment.ProcessId}, version");
      testTerminal.Output.ShouldContain($"socket {nuruDaemonOptions.SocketPath}.");
      testTerminal.Output.ShouldContain($"{NuruDaemonOptions.SocketPathEnvironmentVariable}={nuruDaemonOptions.SocketPath}");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_name_the_build_in_status()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      using TestTerminal testTerminal = new();
      (await NuruDaemonServer.StatusAsync(CreateTerminalApp(testTerminal), nuruDaemonOptions)).ShouldBe(0);
      NuruDaemonStatus? nuruDaemonStatus = await new NuruDaemonClient(nuruDaemonOptions).PingAsync(nuruApp);
      nuruDaemonStatus.ShouldNotBeNull();
      testTerminal.Output.ShouldContain($"dm-app server is running: pid {Environment.ProcessId}, {nuruDaemonStatus.DescribeBuild()}, socket {nuruDaemonStatus.SocketPath}.");
      testTerminal.Output.ShouldNotContain("Also serving");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_resolve_a_relative_socket_path_under_the_socket_directory()
  {
    NuruApp nuruApp = CreateServedApp();
    NuruDaemonOptions nuruDaemonOptions = new() { SocketPath = "dm-relative.sock" };
    string expected = Path.Combine(NuruDaemonPaths.GetDefaultSocketDirectory(), "dm-relative.sock");
    nuruDaemonOptions.ResolveSocketPath(nuruApp).ShouldBe(expected);

    string previous = Environment.CurrentDirectory;
    Environment.CurrentDirectory = Path.GetTempPath();
    try
    {
      nuruDaemonOptions.ResolveSocketPath(nuruApp).ShouldBe(expected);
    }
    finally
    {
      Environment.CurrentDirectory = previous;
    }

    await Task.CompletedTask;
  }

  public static async Task Should_require_an_owner_only_socket_directory()
  {
    if (OperatingSystem.IsWindows())
      return;

    NuruApp nuruApp = CreateServedApp();
    string root = Directory.CreateTempSubdirectory("nuru-dm-").FullName;

    NuruDaemonOptions freshNuruDaemonOptions = new() { SocketPath = Path.Combine(root, "new", "dm.sock") };
    NuruDaemonPaths.EnsureSocketDirectory(freshNuruDaemonOptions.SocketPath);
    File.GetUnixFileMode(Path.Combine(root, "new")).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

    string shared = Path.Combine(root, "shared");
    Directory.CreateDirectory(shared);
    File.SetUnixFileMode(shared, (UnixFileMode)0b111_111_111);
    string link = Path.Combine(root, "link");
    Directory.CreateSymbolicLink(link, Path.Combine(root, "new"));
    foreach (string directory in new[] { shared, link })
    {
      NuruDaemonOptions nuruDaemonOptions = new() { SocketPath = Path.Combine(directory, "dm.sock"), IdleTimeout = TimeSpan.Zero };
      NuruDaemonPaths.CheckSocketDirectory(nuruDaemonOptions.SocketPath).ShouldNotBeNull();

      using TestTerminal testTerminal = new();
      NuruApp refusedNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .WithName("dm-app")
        .Map("dm-other").WithHandler(() => "other").AsQuery().Done()
        .Build();
      (await NuruDaemonServer.RunAsync(refusedNuruApp, nuruDaemonOptions)).ShouldBe(1);
      testTerminal.ErrorOutput.ShouldContain("socket directory");
      File.Exists(nuruDaemonOptions.SocketPath).ShouldBeFalse();

      NuruForwardRequest requireNuruForwardRequest = NuruForwardRequest.ForArgs("dm-add {x:int} {y:int}", ["dm-add", "1", "2"], null, NuruForwardMode.Require);
      NuruForwardResult refusedNuruForwardResult = await new NuruDaemonClient(nuruDaemonOptions).ForwardAsync(nuruApp, requireNuruForwardRequest, CancellationToken.None);
      refusedNuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.NotStarted);
      refusedNuruForwardResult.ExitCode.ShouldBe(1);
      refusedNuruForwardResult.ErrorOutput.ShouldContain("socket directory");
    }

    Directory.Delete(root, recursive: true);
  }

  public static async Task Should_default_to_a_per_user_socket_named_for_the_app()
  {
    string path = NuruDaemonPaths.GetDefaultSocketPath("my app/name");
    Path.GetFileName(path).ShouldBe("my_app_name.sock");
    path.ShouldStartWith(NuruDaemonPaths.GetDefaultSocketDirectory());
    path.Length.ShouldBeLessThanOrEqualTo(100);

    string longPath = NuruDaemonPaths.GetDefaultSocketPath(new string('x', 200));
    longPath.Length.ShouldBeLessThanOrEqualTo(100);
    longPath.ShouldEndWith(".sock");
    await Task.CompletedTask;
  }

  public static async Task Should_select_a_new_socket_when_only_an_app_library_changes()
  {
    const string AssemblyListKey = "TRUSTED_PLATFORM_ASSEMBLIES";
    object? original = AppContext.GetData(AssemblyListKey);
    NuruApp nuruApp = CreateServedApp();
    string library = Path.Combine(AppContext.BaseDirectory, Path.GetRandomFileName() + ".dll");
    string other = Path.Combine(AppContext.BaseDirectory, Path.GetRandomFileName() + ".dll");
    string external = Path.Combine(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory) + "-other", "external.dll");
    try
    {
      await File.WriteAllTextAsync(library, "");
      await File.WriteAllTextAsync(other, "");
      AppContext.SetData(AssemblyListKey, null);
      string entryOnly = NuruDaemonPaths.GetBuildId(nuruApp);
      AppContext.SetData(AssemblyListKey, external);
      NuruDaemonPaths.GetBuildId(nuruApp).ShouldBe(entryOnly);

      AppContext.SetData(AssemblyListKey, string.Join(Path.PathSeparator, library, other, external));
      string before = NuruDaemonPaths.GetBuildId(nuruApp);
      before.ShouldNotBe(entryOnly);
      AppContext.SetData(AssemblyListKey, string.Join(Path.PathSeparator, other, library));
      NuruDaemonPaths.GetBuildId(nuruApp).ShouldBe(before);

      File.SetLastWriteTimeUtc(library, File.GetLastWriteTimeUtc(library).AddMinutes(-1));
      string after = NuruDaemonPaths.GetBuildId(nuruApp);
      after.ShouldNotBe(before);
      NuruDaemonPaths.GetDefaultSocketPath("dm-app", after).ShouldNotBe(NuruDaemonPaths.GetDefaultSocketPath("dm-app", before));
    }
    finally
    {
      AppContext.SetData(AssemblyListKey, original);
      File.Delete(library);
      File.Delete(other);
    }
  }

  public static async Task Should_default_to_one_socket_per_build()
  {
    string a = NuruDaemonPaths.GetDefaultSocketPath("my app/name", "build-a");
    Path.GetFileName(a).ShouldMatch("^my_app_name-[0-9a-f]{8}\\.sock$");
    NuruDaemonPaths.GetDefaultSocketPath("my app/name", "build-a").ShouldBe(a);
    NuruDaemonPaths.GetDefaultSocketPath("my app/name", "build-b").ShouldNotBe(a);

    string longPath = NuruDaemonPaths.GetDefaultSocketPath(new string('x', 200), "build-a");
    longPath.Length.ShouldBeLessThanOrEqualTo(100);
    Path.GetFileName(longPath).ShouldMatch("^[0-9a-f]{16}-[0-9a-f]{8}\\.sock$");

    if (Environment.GetEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable) is null)
    {
      NuruApp nuruApp = CreateServedApp();
      new NuruDaemonOptions().ResolveSocketPath(nuruApp).ShouldBe(NuruDaemonPaths.GetDefaultSocketPath("dm-app", NuruDaemonPaths.GetBuildId(nuruApp)));
    }

    await Task.CompletedTask;
  }
}
}
