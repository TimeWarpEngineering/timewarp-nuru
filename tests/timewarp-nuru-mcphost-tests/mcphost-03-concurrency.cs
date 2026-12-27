#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins McpHost concurrency (task 508-016): tools/call requests run at once over one MCP session, in-
// process and forwarded to a served app's server; notifications/cancelled cancels only that call;
// ExclusiveCalls serializes in-process calls.
#endregion

#region Design
// The handler's NuruCallContext.CurrentExitCode survives render: 7 is a tool error, 0 is not. The renderer resolves
// the relative path against the call's directory.
// notifications/cancelled for a request cancels that call's token only, and a cancelled request gets no response.
// The server serves one instance of the app and the MCP host forwards from another of the same build; cancelling the
// MCP request closes its forwarded connection and the server cancels that call only.
// The raw JSON-RPC client over pipes exists for requests in flight at once and for notifications/cancelled, because the
// SDK client on protocol 2026-07-28 does not send that notification over a stream transport.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.Concurrency
{
using System.IO.Pipelines;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using TimeWarp.Nuru.Daemon;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
[TestTag("Concurrency")]
public class McpHostConcurrencyTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostConcurrencyTests>();

  private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

  private static NuruApp CreateApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("mcc-app")
      .Map("mcc-hold {name}").WithHandler(async (string name, ITerminal terminal, CancellationToken cancellationToken) =>
      {
        await terminal.WriteLineAsync($"start {name}");
        await CcConsole.WriteLineAsync($"console {name}");
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
        return $"done {name}";
      }).AsQuery().Done()
      .Map("mcc-wait {name}").WithHandler(async (string name, CancellationToken cancellationToken) =>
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
      .Map("mcc-free {n:int}").WithHandler((int n) => CcTracker.CurrentCcTracker.RunAsync(n)).AsQuery().Done()
      .Map<MccCodeQuery>()
      .Build();
    return nuruApp;
  }

  private static CallToolRequestParams Call(string name, string argumentsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(argumentsJson);
    return new CallToolRequestParams
    {
      Name = name,
      Arguments = jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone())
    };
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));

  public static async Task Should_run_tool_calls_concurrently_over_one_session()
  {
    NuruApp nuruApp = CreateApp();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    await using McpSession mcpSession = await McpSession.StartAsync(nuruApp, new NuruMcpHostOptions());

    Task<CallToolResult> a = mcpSession.McpClient.CallToolAsync(Call("mcc-hold", """{"name":"a"}""")).AsTask();
    Task<CallToolResult> b = mcpSession.McpClient.CallToolAsync(Call("mcc-hold", """{"name":"b"}""")).AsTask();
    await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
    CcRendezvous.CurrentCcRendezvous.ReleaseAll();

    CallToolResult aCallToolResult = await a.WaitAsync(Limit);
    CallToolResult bCallToolResult = await b.WaitAsync(Limit);
    aCallToolResult.IsError.ShouldBe(false);
    bCallToolResult.IsError.ShouldBe(false);
    Text(aCallToolResult).ShouldBe("start a\nconsole a\ndone a");
    Text(bCallToolResult).ShouldBe("start b\nconsole b\ndone b");
  }

  public static async Task Should_return_each_tool_call_the_exit_code_its_handler_set()
  {
    NuruApp nuruApp = CreateApp();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    await using MccRawSession mccRawSession = await MccRawSession.StartAsync(nuruApp);

    Task<JsonElement> a = mccRawSession.CallAsync(30, "mcc-code", """{"name":"a","code":0}""");
    Task<JsonElement> b = mccRawSession.CallAsync(31, "mcc-code", """{"name":"b","code":7}""");
    await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
    CcRendezvous.CurrentCcRendezvous.ReleaseAll();

    JsonElement resultA = await a.WaitAsync(Limit);
    JsonElement resultB = await b.WaitAsync(Limit);
    resultA.GetProperty("isError").GetBoolean().ShouldBeFalse();
    resultB.GetProperty("isError").GetBoolean().ShouldBeTrue();
    MccRawSession.Text(resultA).ShouldBe($"a->{Path.GetFullPath("a")}");
    MccRawSession.Text(resultB).ShouldBe($"b->{Path.GetFullPath("b")}");
  }

  public static async Task Should_return_each_forwarded_tool_call_the_exit_code_its_handler_set()
  {
    NuruApp servedNuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = new()
    {
      SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-mcc-").FullName, "mcc.sock"),
      IdleTimeout = TimeSpan.Zero
    };
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task<int> server = Task.Run(() => NuruDaemonServer.RunAsync(servedNuruApp, nuruDaemonOptions, stopCancellationTokenSource.Token));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    for (int i = 0; i < 100 && await nuruDaemonClient.PingAsync(servedNuruApp) is null; i++)
      await Task.Delay(50);

    try
    {
      NuruApp hostNuruApp = CreateApp();
      hostNuruApp.NuruRouteForwarder = nuruDaemonClient;
      CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
      await using MccRawSession mccRawSession = await MccRawSession.StartAsync(hostNuruApp);

      Task<JsonElement> a = mccRawSession.CallAsync(40, "mcc-code", """{"name":"a","code":7}""");
      Task<JsonElement> b = mccRawSession.CallAsync(41, "mcc-code", """{"name":"b","code":0}""");
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();

      JsonElement resultA = await a.WaitAsync(Limit);
      JsonElement resultB = await b.WaitAsync(Limit);
      resultA.GetProperty("isError").GetBoolean().ShouldBeTrue();
      resultB.GetProperty("isError").GetBoolean().ShouldBeFalse();
      MccRawSession.Text(resultA).ShouldBe($"a->{Path.GetFullPath("a")}");
      MccRawSession.Text(resultB).ShouldBe($"b->{Path.GetFullPath("b")}");
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    }
  }

  public static async Task Should_cancel_only_the_call_the_client_cancelled()
  {
    NuruApp nuruApp = CreateApp();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    await using MccRawSession mccRawSession = await MccRawSession.StartAsync(nuruApp);

    Task<JsonElement> a = mccRawSession.CallAsync(10, "mcc-wait", """{"name":"a"}""");
    Task<JsonElement> b = mccRawSession.CallAsync(11, "mcc-hold", """{"name":"b"}""");
    await CcRendezvous.CurrentCcRendezvous.EnteredAtLeast(1).WaitAsync(Limit);
    await Task.Delay(100);

    await mccRawSession.CancelAsync(10);
    await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
    CcRendezvous.CurrentCcRendezvous.CancelledNames.ShouldBe(["a"]);
    b.IsCompleted.ShouldBeFalse();

    CcRendezvous.CurrentCcRendezvous.ReleaseAll();
    MccRawSession.Text(await b.WaitAsync(Limit)).ShouldBe("start b\nconsole b\ndone b");
    _ = a;
  }

  public static async Task Should_serialize_in_process_calls_with_exclusive_calls()
  {
    NuruApp nuruApp = CreateApp();
    EndpointCapability freeEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "mcc-free {n:int}");

    CcTracker.CurrentCcTracker = new CcTracker();
    NuruMcpToolInvoker concurrentNuruMcpToolInvoker = new(nuruApp);
    CallToolResult[] results = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => concurrentNuruMcpToolInvoker.CallAsync(freeEndpointCapability, Args($$"""{"n":{{i}}}""")))).WaitAsync(Limit);
    results.ShouldAllBe(callToolResult => callToolResult.IsError != true);
    CcTracker.CurrentCcTracker.MaxActive.ShouldBeGreaterThan(1);

    CcTracker.CurrentCcTracker = new CcTracker();
    NuruMcpToolInvoker serialNuruMcpToolInvoker = new(nuruApp, new NuruMcpHostOptions { ExclusiveCalls = true });
    results = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => serialNuruMcpToolInvoker.CallAsync(freeEndpointCapability, Args($$"""{"n":{{i}}}""")))).WaitAsync(Limit);
    results.ShouldAllBe(callToolResult => callToolResult.IsError != true);
    CcTracker.CurrentCcTracker.MaxActive.ShouldBe(1);
  }

  public static async Task Should_run_forwarded_tool_calls_concurrently_and_cancel_them_alone()
  {
    NuruApp servedNuruApp = CreateApp();
    NuruDaemonOptions nuruDaemonOptions = new()
    {
      SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-mcc-").FullName, "mcc.sock"),
      IdleTimeout = TimeSpan.Zero
    };
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task<int> server = Task.Run(() => NuruDaemonServer.RunAsync(servedNuruApp, nuruDaemonOptions, stopCancellationTokenSource.Token));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    for (int i = 0; i < 100 && await nuruDaemonClient.PingAsync(servedNuruApp) is null; i++)
      await Task.Delay(50);

    try
    {
      NuruApp hostNuruApp = CreateApp();
      hostNuruApp.NuruRouteForwarder = nuruDaemonClient;
      CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 3);
      await using MccRawSession mccRawSession = await MccRawSession.StartAsync(hostNuruApp);

      Task<JsonElement> a = mccRawSession.CallAsync(20, "mcc-hold", """{"name":"a"}""");
      Task<JsonElement> b = mccRawSession.CallAsync(21, "mcc-hold", """{"name":"b"}""");
      Task<JsonElement> c = mccRawSession.CallAsync(22, "mcc-wait", """{"name":"c"}""");
      await CcRendezvous.CurrentCcRendezvous.EnteredAtLeast(2).WaitAsync(Limit);
      await Task.Delay(100);

      await mccRawSession.CancelAsync(22);
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      CcRendezvous.CurrentCcRendezvous.CancelledNames.ShouldBe(["c"]);

      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      MccRawSession.Text(await a.WaitAsync(Limit)).ShouldBe("start a\nconsole a\ndone a");
      MccRawSession.Text(await b.WaitAsync(Limit)).ShouldBe("start b\nconsole b\ndone b");
      _ = c;
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    }
  }

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }
}

[NuruRoute("mcc-code", Description = "Set the exit code, return a path result")]
public sealed class MccCodeQuery : IQuery<CcPathResult>
{
  [Option("name", Description = "The name")]
  public string Name { get; set; } = "";

  [Option("code", Description = "The exit code")]
  public int Code { get; set; }

  public sealed class Handler : IRequestHandler<MccCodeQuery, CcPathResult>
  {
    public async ValueTask<CcPathResult> Handle(MccCodeQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      await CcRendezvous.CurrentCcRendezvous.EnterAsync(query.Name, cancellationToken);
      NuruCallContext.CurrentExitCode = query.Code;
      return new CcPathResult(query.Name);
    }
  }
}

internal sealed class McpSession : IAsyncDisposable
{
  private readonly Pipe ToServerPipe = new();
  private readonly Pipe ToClientPipe = new();
  private readonly CancellationTokenSource StopCancellationTokenSource = new();
  private Task ServerTask = Task.CompletedTask;

  public McpClient McpClient { get; private set; } = null!;

  public static async Task<McpSession> StartAsync(NuruApp nuruApp, NuruMcpHostOptions nuruMcpHostOptions)
  {
    McpSession mcpSession = new();
    mcpSession.ServerTask = Task.Run(() => NuruMcpServer.RunAsync(nuruApp, mcpSession.ToServerPipe.Reader.AsStream(), mcpSession.ToClientPipe.Writer.AsStream(), nuruMcpHostOptions, mcpSession.StopCancellationTokenSource.Token));
    StreamClientTransport streamClientTransport = new(mcpSession.ToServerPipe.Writer.AsStream(), mcpSession.ToClientPipe.Reader.AsStream());
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(30));
    mcpSession.McpClient = await McpClient.CreateAsync(streamClientTransport, cancellationToken: timeoutCancellationTokenSource.Token);
    return mcpSession;
  }

  public async ValueTask DisposeAsync()
  {
    await McpClient.DisposeAsync();
    await ToServerPipe.Writer.CompleteAsync();
    await StopCancellationTokenSource.CancelAsync();
    await ServerTask.WaitAsync(TimeSpan.FromSeconds(10));
    await ToClientPipe.Reader.CompleteAsync();
    StopCancellationTokenSource.Dispose();
  }
}

internal sealed class MccRawSession : IAsyncDisposable
{
  private readonly Pipe ToServerPipe = new();
  private readonly Pipe ToClientPipe = new();
  private readonly CancellationTokenSource StopCancellationTokenSource = new();
  private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> Pending = new();
  private readonly SemaphoreSlim WriteLockSemaphoreSlim = new(1, 1);
  private StreamWriter StreamWriter = null!;
  private Task ServerTask = Task.CompletedTask;
  private Task ReaderTask = Task.CompletedTask;

  public static async Task<MccRawSession> StartAsync(NuruApp nuruApp)
  {
    MccRawSession mccRawSession = new();
    mccRawSession.ServerTask = Task.Run(() => NuruMcpServer.RunAsync(nuruApp, mccRawSession.ToServerPipe.Reader.AsStream(), mccRawSession.ToClientPipe.Writer.AsStream(), new NuruMcpHostOptions(), mccRawSession.StopCancellationTokenSource.Token));
    mccRawSession.StreamWriter = new StreamWriter(mccRawSession.ToServerPipe.Writer.AsStream()) { AutoFlush = true, NewLine = "\n" };
    mccRawSession.ReaderTask = Task.Run(mccRawSession.ReadLoopAsync);
    await mccRawSession.RequestAsync(1, "initialize", """{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"mcc-test","version":"1.0.0"}}""");
    await mccRawSession.WriteAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
    return mccRawSession;
  }

  public static string Text(JsonElement result) =>
    string.Join("\n", result.GetProperty("content").EnumerateArray().Select(block => block.GetProperty("text").GetString()));

  public Task<JsonElement> CallAsync(int id, string tool, string argumentsJson) =>
    RequestAsync(id, "tools/call", $$"""{"name":"{{tool}}","arguments":""" + argumentsJson + "}");

  public Task CancelAsync(int id) =>
    WriteAsync($$$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{{id}}},"reason":"test"}}""");

  public async ValueTask DisposeAsync()
  {
    await StopCancellationTokenSource.CancelAsync();
    await ToServerPipe.Writer.CompleteAsync();
    await ServerTask.WaitAsync(TimeSpan.FromSeconds(10));
    await ToClientPipe.Writer.CompleteAsync();
    await ReaderTask.WaitAsync(TimeSpan.FromSeconds(10));
    await StreamWriter.DisposeAsync();
    StopCancellationTokenSource.Dispose();
    WriteLockSemaphoreSlim.Dispose();
  }

  private async Task<JsonElement> RequestAsync(int id, string method, string paramsJson)
  {
    TaskCompletionSource<JsonElement> responseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Pending[id] = responseTaskCompletionSource;
    await WriteAsync($$"""{"jsonrpc":"2.0","id":{{id}},"method":"{{method}}","params":{{paramsJson}}}""");
    return await responseTaskCompletionSource.Task;
  }

  private async Task WriteAsync(string line)
  {
    await WriteLockSemaphoreSlim.WaitAsync();
    try
    {
      await StreamWriter.WriteLineAsync(line);
    }
    finally
    {
      WriteLockSemaphoreSlim.Release();
    }
  }

  private async Task ReadLoopAsync()
  {
    using StreamReader streamReader = new(ToClientPipe.Reader.AsStream());
    while (await streamReader.ReadLineAsync() is string line)
    {
      using JsonDocument messageJsonDocument = JsonDocument.Parse(line);
      if (!messageJsonDocument.RootElement.TryGetProperty("id", out JsonElement id) || id.ValueKind != JsonValueKind.Number
        || !Pending.TryRemove(id.GetInt32(), out TaskCompletionSource<JsonElement>? responseTaskCompletionSource))
      {
        continue;
      }

      if (messageJsonDocument.RootElement.TryGetProperty("result", out JsonElement result))
        responseTaskCompletionSource.TrySetResult(result.Clone());
      else
        responseTaskCompletionSource.TrySetException(new InvalidOperationException(messageJsonDocument.RootElement.ToString()));
    }
  }
}
}
