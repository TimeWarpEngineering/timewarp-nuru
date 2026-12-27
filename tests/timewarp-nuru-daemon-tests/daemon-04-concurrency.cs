#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins TimeWarp.Nuru.Daemon concurrency (task 508-016): forwarded calls run at once with their own output,
// exit code, and working directory; exclusive routes serialize; cancelling one call cancels only it; a
// mixed soak returns every caller its own result.
#endregion

#region Design
// Run and invoke requests carry their own "cwd", as a forwarding CLI or MCP host in another directory sends it.
// The handler's NuruCallContext.CurrentExitCode is the call's exit code after render, and the renderer resolves a
// relative path against the caller's directory.
// While both handlers are inside at once, ping still answers and the server process's own state does not move.
// An exclusive route under ExclusiveCalls does not wait for its own call.
// The forwarding CLI giving up (Ctrl+C) closes its connection and the server cancels that call only.
// Idle time counts from the last call to finish.
// A problem result's status is the exit code; its title and detail are stderr.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.Concurrency
{
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using OneOf;
using TimeWarp.Foundation.Types;
using TimeWarp.Nuru.Daemon;

[TestTag("Daemon")]
[TestTag("Concurrency")]
public class DaemonConcurrencyTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonConcurrencyTests>();

  private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

  private static NuruApp CreateApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("dcc-app")
      .Map("dcc-hold {name}").WithHandler(async (string name, ITerminal terminal, CancellationToken cancellationToken) =>
      {
        await terminal.WriteLineAsync($"start {name}");
        await CcConsole.WriteLineAsync($"console {name}");
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
        NuruCallContext.CurrentExitCode = name == "a" ? 3 : 4;
        return $"{name}@{NuruCallContext.CurrentDirectory}";
      }).AsCommand().Done()
      .Map("dcc-wait {name}").WithHandler(async (string name, CancellationToken cancellationToken) =>
      {
        try
        {
          await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
          CcRendezvous.CurrentCcRendezvous.Cancelled(name);
          throw;
        }
      }).AsCommand().Done()
      .Map("dcc-excl {n:int}").WithHandler((int n) => CcTracker.CurrentCcTracker.RunAsync(n)).AsQuery().Exclusive().Done()
      .Map("dcc-free {n:int}").WithHandler((int n) => CcTracker.CurrentCcTracker.RunAsync(n)).AsQuery().Done()
      .Map<DccSoakQuery>()
      .Map<DccCodeQuery>()
      .Build();
    return nuruApp;
  }

  private static NuruDaemonOptions CreateOptions(TimeSpan? idleTimeout = null, bool exclusiveCalls = false) => new()
  {
    SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-dcc-").FullName, "dcc.sock"),
    IdleTimeout = idleTimeout ?? TimeSpan.Zero,
    ExclusiveCalls = exclusiveCalls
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

  private static async Task<(int ExitCode, string Stdout, string Stderr)> RunInAsync(string socketPath, string workingDirectory, params string[] args)
  {
    using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath));
    await using NetworkStream networkStream = new(socket);
    using MemoryStream requestMemoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(requestMemoryStream))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteNumber("v", 1);
      utf8JsonWriter.WriteString("op", "run");
      utf8JsonWriter.WriteStartArray("args");
      foreach (string arg in args)
        utf8JsonWriter.WriteStringValue(arg);
      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteString("cwd", workingDirectory);
      utf8JsonWriter.WriteEndObject();
    }

    requestMemoryStream.WriteByte((byte)'\n');
    await networkStream.WriteAsync(requestMemoryStream.ToArray());
    using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
    using JsonDocument responseJsonDocument = JsonDocument.Parse(await streamReader.ReadLineAsync() ?? "{}");
    JsonElement root = responseJsonDocument.RootElement;
    return (root.GetProperty("exitCode").GetInt32(), root.GetProperty("stdout").GetString()!, root.GetProperty("stderr").GetString()!);
  }

  private static async Task<(int ExitCode, string Rendered, string Stderr)> InvokeInAsync(string socketPath, string workingDirectory, string route, string argumentsJson)
  {
    using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath));
    await using NetworkStream networkStream = new(socket);
    using JsonDocument argumentsJsonDocument = JsonDocument.Parse(argumentsJson);
    using MemoryStream requestMemoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(requestMemoryStream))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteNumber("v", 1);
      utf8JsonWriter.WriteString("op", "invoke");
      utf8JsonWriter.WriteString("route", route);
      utf8JsonWriter.WritePropertyName("arguments");
      argumentsJsonDocument.RootElement.WriteTo(utf8JsonWriter);
      utf8JsonWriter.WriteString("cwd", workingDirectory);
      utf8JsonWriter.WriteEndObject();
    }

    requestMemoryStream.WriteByte((byte)'\n');
    await networkStream.WriteAsync(requestMemoryStream.ToArray());
    using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
    using JsonDocument responseJsonDocument = JsonDocument.Parse(await streamReader.ReadLineAsync() ?? "{}");
    JsonElement root = responseJsonDocument.RootElement;
    return (root.GetProperty("exitCode").GetInt32(), root.GetProperty("rendered").GetString()!, root.GetProperty("stderr").GetString()!);
  }

  public static async Task Should_return_the_exit_code_and_directory_of_each_invoked_call_through_render()
  {
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    string dirA = Directory.CreateTempSubdirectory("dcc-ia-").FullName;
    string dirB = Directory.CreateTempSubdirectory("dcc-ib-").FullName;
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      Task<(int ExitCode, string Rendered, string Stderr)> a = InvokeInAsync(nuruDaemonOptions.SocketPath!, dirA, "dcc-code", """{"name":"a","code":5}""");
      Task<(int ExitCode, string Rendered, string Stderr)> b = InvokeInAsync(nuruDaemonOptions.SocketPath!, dirB, "dcc-code", """{"name":"b","code":6}""");
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();

      (int ExitCode, string Rendered, string Stderr) resultA = await a.WaitAsync(Limit);
      (int ExitCode, string Rendered, string Stderr) resultB = await b.WaitAsync(Limit);
      resultA.ExitCode.ShouldBe(5, resultA.Stderr);
      resultB.ExitCode.ShouldBe(6, resultB.Stderr);
      resultA.Rendered.ShouldBe($"a->{Path.Combine(dirA, "a")}\n");
      resultB.Rendered.ShouldBe($"b->{Path.Combine(dirB, "b")}\n");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_run_forwarded_calls_concurrently_each_with_its_own_output_exit_code_and_directory()
  {
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    string dirA = Directory.CreateTempSubdirectory("dcc-a-").FullName;
    string dirB = Directory.CreateTempSubdirectory("dcc-b-").FullName;
    string processDirectory = Environment.CurrentDirectory;
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      Task<(int ExitCode, string Stdout, string Stderr)> a = RunInAsync(nuruDaemonOptions.SocketPath!, dirA, "dcc-hold", "a");
      Task<(int ExitCode, string Stdout, string Stderr)> b = RunInAsync(nuruDaemonOptions.SocketPath!, dirB, "dcc-hold", "b");

      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      (await new NuruDaemonClient(nuruDaemonOptions).PingAsync(nuruApp)).ShouldNotBeNull();
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();

      (int ExitCode, string Stdout, string Stderr) resultA = await a.WaitAsync(Limit);
      (int ExitCode, string Stdout, string Stderr) resultB = await b.WaitAsync(Limit);
      resultA.ExitCode.ShouldBe(3);
      resultB.ExitCode.ShouldBe(4);
      resultA.Stdout.ShouldBe($"start a\nconsole a\na@{dirA}\n");
      resultB.Stdout.ShouldBe($"start b\nconsole b\nb@{dirB}\n");
      resultA.Stderr.ShouldBeEmpty();
      resultB.Stderr.ShouldBeEmpty();

      Environment.CurrentDirectory.ShouldBe(processDirectory);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_serialize_exclusive_routes_and_every_call_with_exclusive_calls()
  {
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      CcTracker.CurrentCcTracker = new CcTracker();
      NuruForwardResult[] exclusive = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => nuruDaemonClient.RunAsync(nuruApp, ["dcc-excl", $"{i}"]))).WaitAsync(Limit);
      exclusive.ShouldAllBe(nuruForwardResult => nuruForwardResult.ExitCode == 0);
      CcTracker.CurrentCcTracker.MaxActive.ShouldBe(1);

      CcTracker.CurrentCcTracker = new CcTracker();
      NuruForwardResult[] free = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => nuruDaemonClient.RunAsync(nuruApp, ["dcc-free", $"{i}"]))).WaitAsync(Limit);
      free.ShouldAllBe(nuruForwardResult => nuruForwardResult.ExitCode == 0);
      CcTracker.CurrentCcTracker.MaxActive.ShouldBeGreaterThan(1);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }

    NuruDaemonOptions serialNuruDaemonOptions = CreateOptions(exclusiveCalls: true);
    (server, stopCancellationTokenSource) = await StartAsync(nuruApp, serialNuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(serialNuruDaemonOptions);
      CcTracker.CurrentCcTracker = new CcTracker();
      NuruForwardResult[] free = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => nuruDaemonClient.RunAsync(nuruApp, ["dcc-free", $"{i}"]))).WaitAsync(Limit);
      free.ShouldAllBe(nuruForwardResult => nuruForwardResult.ExitCode == 0);
      CcTracker.CurrentCcTracker.MaxActive.ShouldBe(1);

      CcTracker.CurrentCcTracker = new CcTracker();
      (await nuruDaemonClient.RunAsync(nuruApp, ["dcc-excl", "1"]).WaitAsync(Limit)).ExitCode.ShouldBe(0);
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_cancel_only_the_call_whose_client_went_away()
  {
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      using CancellationTokenSource cancelACancellationTokenSource = new();
      Task<NuruForwardResult> a = nuruDaemonClient.RunAsync(nuruApp, ["dcc-wait", "a"], cancelACancellationTokenSource.Token);
      Task<NuruForwardResult> b = nuruDaemonClient.RunAsync(nuruApp, ["dcc-hold", "b"]);
      await CcRendezvous.CurrentCcRendezvous.EnteredAtLeast(1).WaitAsync(Limit);
      await Task.Delay(100);

      await cancelACancellationTokenSource.CancelAsync();
      await Should.ThrowAsync<OperationCanceledException>(() => a.WaitAsync(Limit));
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      CcRendezvous.CurrentCcRendezvous.CancelledNames.ShouldBe(["a"]);
      b.IsCompleted.ShouldBeFalse();

      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      NuruForwardResult bNuruForwardResult = await b.WaitAsync(Limit);
      bNuruForwardResult.ExitCode.ShouldBe(4);
      bNuruForwardResult.Output.ShouldContain("b@");
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }

  public static async Task Should_not_stop_for_idle_while_a_call_runs()
  {
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions(TimeSpan.FromSeconds(1));
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 1);
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    using (stopCancellationTokenSource)
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      Task<NuruForwardResult> call = nuruDaemonClient.RunAsync(nuruApp, ["dcc-hold", "b"]);
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);

      await Task.Delay(TimeSpan.FromSeconds(2.5));
      server.IsCompleted.ShouldBeFalse();
      (await nuruDaemonClient.PingAsync(nuruApp)).ShouldNotBeNull();

      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      (await call.WaitAsync(Limit)).ExitCode.ShouldBe(4);

      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    }
  }

  public static async Task Should_return_every_caller_its_own_result_under_load()
  {
    const int Calls = 64;
    NuruApp nuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = CreateOptions();
    (Task<int> server, CancellationTokenSource stopCancellationTokenSource) = await StartAsync(nuruApp, nuruDaemonOptions);
    try
    {
      NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
      Task<(int N, bool Invoked, NuruForwardResult Result)>[] calls =
      [
        .. Enumerable.Range(0, Calls).Select(async n =>
        {
          bool invoked = n % 4 >= 2;
          NuruForwardResult nuruForwardResult;
          if (invoked)
          {
            using JsonDocument argumentsJsonDocument = JsonDocument.Parse($$"""{"n":{{n}}}""");
            nuruForwardResult = await nuruDaemonClient.InvokeAsync(nuruApp, "dcc-soak", argumentsJsonDocument.RootElement);
          }
          else
          {
            nuruForwardResult = await nuruDaemonClient.RunAsync(nuruApp, ["dcc-soak", "--n", $"{n}"]);
          }

          return (n, invoked, nuruForwardResult);
        })
      ];

      foreach ((int n, bool invoked, NuruForwardResult resultNuruForwardResult) in await Task.WhenAll(calls).WaitAsync(Limit))
      {
        string text = invoked ? resultNuruForwardResult.RenderedOutput : resultNuruForwardResult.Output;
        if (n % 2 == 0)
        {
          resultNuruForwardResult.ExitCode.ShouldBe(0, $"call {n}: {resultNuruForwardResult.ErrorOutput}");
          text.TrimEnd().ShouldBe($"soak {n}");
          resultNuruForwardResult.ErrorOutput.ShouldBeEmpty();
        }
        else
        {
          resultNuruForwardResult.ExitCode.ShouldBe(DccSoakQuery.StatusFor(n), $"call {n}");
          resultNuruForwardResult.ErrorOutput.ShouldContain($"Soak {n} failed");
          resultNuruForwardResult.ErrorOutput.ShouldContain($"odd {n}");
          text.ShouldBeEmpty();
        }
      }
    }
    finally
    {
      await StopAsync(server, stopCancellationTokenSource);
    }
  }
}

[NuruRoute("dcc-soak", Description = "Return the number, or a problem for odd numbers")]
public sealed class DccSoakQuery : IQuery<OneOf<string, SharedProblemDetails>>
{
  [Option("n", Description = "The number")]
  public int N { get; set; }

  public static int StatusFor(int n) => 10 + (n % 7);

  public sealed class Handler : IRequestHandler<DccSoakQuery, OneOf<string, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<string, SharedProblemDetails>> Handle(DccSoakQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      await Task.Delay(query.N % 5, cancellationToken);
      return query.N % 2 == 0
        ? $"soak {query.N}"
        : new SharedProblemDetails { Type = "https://example.test/dcc", Title = $"Soak {query.N} failed", Status = StatusFor(query.N), Detail = $"odd {query.N}" };
    }
  }
}
[NuruRoute("dcc-code", Description = "Set the exit code, return a path result")]
public sealed class DccCodeQuery : IQuery<CcPathResult>
{
  [Option("name", Description = "The name")]
  public string Name { get; set; } = "";

  [Option("code", Description = "The exit code")]
  public int Code { get; set; }

  public sealed class Handler : IRequestHandler<DccCodeQuery, CcPathResult>
  {
    public async ValueTask<CcPathResult> Handle(DccCodeQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      await CcRendezvous.CurrentCcRendezvous.EnterAsync(query.Name, cancellationToken);
      NuruCallContext.CurrentExitCode = query.Code;
      return new CcPathResult(query.Name);
    }
  }
}

}
