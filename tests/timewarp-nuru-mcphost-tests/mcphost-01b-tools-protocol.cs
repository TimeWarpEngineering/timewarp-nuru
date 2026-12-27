#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj

#region Purpose
// Pins TimeWarp.Nuru.McpHost (task 508-004): group filter, instructions, the JSON-RPC protocol, bind errors,
// the route forwarder, console capture, and the mcp route help line.
#endregion

#region Design
// An [Operation(Group)] is the groupPath the tools filter reads; the tool keeps the operation name.
// An unknown key gives a tool result with isError, not a JSON-RPC error.
// A served app's forwarder takes the call and the text is what the server rendered; structured content parses the
// rendered number back by the catalog return type. A failed forwarded call (a bind error in the server) is a tool error
// with its message. A forwarder that declines (no server) leaves the call local.
// Without UseTerminal, handlers get the default terminal, which writes to the console.
// Help keeps the route column at its natural width, and a narrow test terminal wraps the description onto continuation
// lines, so the test joins the mcp row's last cell with the rows below it.
// A method group keeps the handler void; ITerminal.WriteLine as a lambda body would make its return value the result.
// The recording forwarder records forwarded requests and answers with a fixed result; null means run locally.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.ToolsProtocol
{
using System.IO.Pipelines;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using OneOf;
using TimeWarp.Contracts;
using TimeWarp.Foundation.Types;
using TimeWarp.Nuru;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostToolsProtocolTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostToolsProtocolTests>();

  private static NuruApp CreateApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("mh-app")
      .WithDescription("McpHost test app")
      .Map("mh-greet {name}").WithHandler((string name) => $"Hello, {name}!").WithDescription("Greet someone").AsQuery().Done()
      .Map("mh-run --count {count:int} --verbose").WithHandler((int count, bool verbose) => verbose ? count * 10 : count).AsCommand().Done()
      .Map("mh-tags --tag {t}*").WithHandler((string[] t) => string.Join("+", t)).AsCommand().Done()
      .WithGroupPrefix("mh-admin")
        .Map("reset").WithHandler(() => "reset").AsCommand().Done()
      .Done()
      .Map<MhProblemQuery>()
      .Map<MhSymbolQuery>()
      .Build();
    return nuruApp;
  }

  public static async Task Should_exclude_fluent_descriptions_from_tool_names()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("mh-show {name|Full user name} --upper,-u|Convert to uppercase")
        .WithHandler((string name, bool upper) => upper ? name.ToUpperInvariant() : name).AsQuery().Done()
      .Build();

    EndpointCapability endpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single();
    endpointCapability.LiteralWords.ShouldBe(["mh-show"]);
    NuruMcpToolCatalog.GetToolName(endpointCapability).ShouldBe("mh-show");
    await Task.CompletedTask;
  }

  public static async Task Should_suffix_colliding_tool_names()
  {
    EndpointCapability firstEndpointCapability = Endpoint("deploy {env}", ["deploy"]);
    EndpointCapability secondEndpointCapability = Endpoint("deploy {env} {tag}", ["deploy"]);
    CapabilitiesResponse catalogCapabilitiesResponse = new() { Name = "x", Version = "1", Endpoints = [firstEndpointCapability, secondEndpointCapability] };

    string[] names = [.. NuruMcpToolCatalog.CreateTools(catalogCapabilitiesResponse).Select(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name)];

    names.ShouldBe(["deploy", "deploy_2"]);

    NuruMcpHostOptions nuruMcpHostOptions = new() { RouteFilter = endpointCapability => endpointCapability.Pattern != firstEndpointCapability.Pattern };
    NuruMcpToolDefinition remainingNuruMcpToolDefinition = NuruMcpToolCatalog.CreateTools(catalogCapabilitiesResponse, nuruMcpHostOptions).Single();
    remainingNuruMcpToolDefinition.EndpointCapability.ShouldBe(secondEndpointCapability);
    remainingNuruMcpToolDefinition.Tool.Name.ShouldBe("deploy");

    NuruMcpToolCatalog.GetToolName(Endpoint("deploy {env}", null)).ShouldBe(NuruMcpHostOptions.DefaultRouteToolName);
    NuruMcpToolCatalog.GetToolName(Endpoint("", [])).ShouldBe(NuruMcpHostOptions.DefaultRouteToolName);
    await Task.CompletedTask;
  }

  public static async Task Should_publish_only_the_filtered_group()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    string[] names = [.. NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse, new NuruMcpHostOptions { GroupFilter = "MH-ADMIN" }).Select(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name)];

    names.ShouldBe(["mh-admin_reset"]);
    await Task.CompletedTask;
  }

  public static async Task Should_exclude_a_route_from_the_filtered_group_over_the_protocol()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    NuruMcpHostOptions nuruMcpHostOptions = new()
    {
      GroupFilter = "mh-symbols",
      RouteFilter = endpointCapability => endpointCapability.Pattern != "mh-get-symbol"
    };
    await using RawMcpSession rawMcpSession = new(nuruApp, nuruMcpHostOptions);
    await rawMcpSession.InitializeAsync();

    JsonElement list = await rawMcpSession.RequestAsync("tools/list", "{}");
    list.GetProperty("tools").GetArrayLength().ShouldBe(0);
  }

  public static async Task Should_filter_by_operation_group_without_renaming_the_tool()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    foreach (string filter in new[] { "mh-symbols", "mh-symbols.read", "MH-SYMBOLS READ" })
    {
      NuruMcpToolDefinition[] tools = [.. NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse, new NuruMcpHostOptions { GroupFilter = filter })];

      tools.Select(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name).ShouldBe(["mh-get-symbol"]);
      tools[0].Tool.Description.ShouldBe("Look up a symbol\n\nUse the full name.\nCase matters.");
      tools[0].EndpointCapability.Description.ShouldBe("Look up a symbol");
      tools[0].EndpointCapability.Pattern.ShouldBe("mh-get-symbol");
      tools[0].EndpointCapability.GroupPath.ShouldBe(["mh-symbols", "read"]);
    }

    NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse, new NuruMcpHostOptions { GroupFilter = "mh-symbols.write" }).ShouldBeEmpty();
    NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse).Select(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name).ShouldContain("mh-get-symbol");
    await Task.CompletedTask;
  }

  public static async Task Should_build_instructions_from_description_and_app_text()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    NuruMcpToolCatalog.CreateInstructions(nuruApp.CapabilitiesResponse).ShouldBe("McpHost test app");
    NuruMcpToolCatalog.CreateInstructions(nuruApp.CapabilitiesResponse, new NuruMcpHostOptions { Instructions = "Prefer mh-greet." })
      .ShouldBe("McpHost test app\n\nPrefer mh-greet.");
    await Task.CompletedTask;
  }

  public static async Task Should_list_and_call_tools_over_the_protocol()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    await using RawMcpSession rawMcpSession = new(nuruApp, new NuruMcpHostOptions { Instructions = "Prefer mh-greet." });

    JsonElement init = await rawMcpSession.InitializeAsync();
    init.GetProperty("serverInfo").GetProperty("name").GetString().ShouldBe("mh-app");
    init.GetProperty("instructions").GetString().ShouldBe("McpHost test app\n\nPrefer mh-greet.");

    JsonElement list = await rawMcpSession.RequestAsync("tools/list", "{}");
    JsonElement[] tools = [.. list.GetProperty("tools").EnumerateArray()];
    JsonElement greet = tools.Single(t => t.GetProperty("name").GetString() == "mh-greet");
    greet.GetProperty("description").GetString().ShouldBe("Greet someone");
    greet.GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean().ShouldBeTrue();
    greet.GetProperty("inputSchema").GetProperty("required")[0].GetString().ShouldBe("name");

    JsonElement hello = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-greet","arguments":{"name":"Ada"}}""");
    IsError(hello).ShouldBeFalse();
    Text(hello).ShouldBe("Hello, Ada!");

    JsonElement run = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-run","arguments":{"count":4,"verbose":true}}""");
    Text(run).ShouldBe("40");

    JsonElement grouped = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-admin_reset","arguments":{}}""");
    Text(grouped).ShouldBe("reset");

    JsonElement repeated = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-tags","arguments":{"tag":["a","b"]}}""");
    Text(repeated).ShouldBe("a+b");
  }

  public static async Task Should_report_bind_errors_as_tool_errors()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    await using RawMcpSession rawMcpSession = new(nuruApp, new NuruMcpHostOptions());
    await rawMcpSession.InitializeAsync();

    JsonElement unknown = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-greet","arguments":{"name":"Ada","nope":1}}""");
    IsError(unknown).ShouldBeTrue();
    Text(unknown).ShouldContain("Unknown key 'nope'");

    JsonElement missing = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-greet","arguments":{}}""");
    IsError(missing).ShouldBeTrue();
    Text(missing).ShouldContain("Missing required value 'name'");

    JsonElement wrongType = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-run","arguments":{"count":"4"}}""");
    IsError(wrongType).ShouldBeTrue();

    JsonElement problem = await rawMcpSession.RequestAsync("tools/call", """{"name":"mh-problem","arguments":{"fail":true}}""");
    IsError(problem).ShouldBeTrue();
    Text(problem).ShouldContain("Bad input");
  }

  public static async Task Should_match_json_args_messages_for_the_same_arguments()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    EndpointCapability greetEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "mh-greet {name}");
    using JsonDocument argumentsJsonDocument = JsonDocument.Parse("""{"name":"Ada","nope":1}""");

    nuruApp.TryBind(greetEndpointCapability.Pattern, argumentsJsonDocument.RootElement, out _, out NuruBindError? nuruBindError).ShouldBeFalse();
    NuruMcpToolInvoker nuruMcpToolInvoker = new(nuruApp);
    CallToolResult callToolResult = await nuruMcpToolInvoker.CallAsync(greetEndpointCapability, argumentsJsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone()));

    callToolResult.IsError.ShouldBe(true);
    ((TextContentBlock)callToolResult.Content[0]).Text.ShouldBe(nuruBindError!.Message);
  }

  public static async Task Should_send_tool_calls_to_the_route_forwarder()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    EndpointCapability greetEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "mh-greet {name}");
    EndpointCapability runEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern.StartsWith("mh-run", StringComparison.Ordinal));

    McpRecordingForwarder mcpRecordingForwarder = new(new NuruForwardResult(0, "", "", "Hello from server\n"));
    nuruApp.NuruRouteForwarder = mcpRecordingForwarder;
    CallToolResult forwardedCallToolResult = await new NuruMcpToolInvoker(nuruApp).CallAsync(greetEndpointCapability, Args("""{"name":"Ada"}"""));
    forwardedCallToolResult.IsError.ShouldBe(false);
    ((TextContentBlock)forwardedCallToolResult.Content[0]).Text.ShouldBe("Hello from server");
    NuruForwardRequest nuruForwardRequest = mcpRecordingForwarder.Requests.Single();
    nuruForwardRequest.Route.ShouldBe(greetEndpointCapability.Pattern);
    nuruForwardRequest.Args.ShouldBeNull();
    nuruForwardRequest.JsonArguments.ShouldBe("""{"name":"Ada"}""");

    nuruApp.NuruRouteForwarder = new McpRecordingForwarder(new NuruForwardResult(0, "", "", "42\n"));
    CallToolResult numberCallToolResult = await new NuruMcpToolInvoker(nuruApp, new NuruMcpHostOptions { NuruMcpContentFormat = NuruMcpContentFormat.Json })
      .CallAsync(runEndpointCapability, Args("""{"count":42}"""));
    numberCallToolResult.StructuredContent!.Value.GetProperty("result").GetInt32().ShouldBe(42);

    nuruApp.NuruRouteForwarder = new McpRecordingForwarder(new NuruForwardResult(1, "", "Error: Unknown key 'nope' for 'mh-greet {name}'.\n"));
    CallToolResult failedCallToolResult = await new NuruMcpToolInvoker(nuruApp).CallAsync(greetEndpointCapability, Args("""{"nope":1}"""));
    failedCallToolResult.IsError.ShouldBe(true);
    ((TextContentBlock)failedCallToolResult.Content[0]).Text.ShouldBe("Error: Unknown key 'nope' for 'mh-greet {name}'.");

    nuruApp.NuruRouteForwarder = new McpRecordingForwarder(null);
    CallToolResult callToolResult = await new NuruMcpToolInvoker(nuruApp).CallAsync(greetEndpointCapability, Args("""{"name":"Ada"}"""));
    ((TextContentBlock)callToolResult.Content[0]).Text.ShouldBe("Hello, Ada!");
  }

  public static async Task Should_capture_default_terminal_output_into_the_result()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("mh-term").WithHandler(McpHostToolsProtocolTests.WriteViaTerminal).AsCommand().Done()
      .Build();
    EndpointCapability endpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single();

    CallToolResult callToolResult = await new NuruMcpToolInvoker(nuruApp).CallAsync(endpointCapability, null);

    callToolResult.IsError.ShouldBe(false);
    ((TextContentBlock)callToolResult.Content.Single()).Text.ShouldBe("via terminal");
  }

  public static async Task Should_list_the_mcp_route_in_help_when_added()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("mh-help-only").WithHandler(() => "x").AsQuery().Done()
      .AddMcpRoute(instructions: "Use mh-help-only.", groupFilter: "none", nuruMcpContentFormat: NuruMcpContentFormat.Json)
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);

    List<string> parts = [];
    bool inRow = false;
    foreach (string line in testTerminal.Output.Split('\n'))
    {
      string visible = line.TrimEnd('\r').Trim();
      string[] cells = visible.StartsWith('│')
        ? [.. visible.Split('│')[1..^1].Select(cell => cell.Trim())]
        : [];
      if (cells.Length < 2)
      {
        if (inRow) break;
        continue;
      }

      if (!inRow && cells[0] == "mcp")
      {
        inRow = true;
      }
      else if (!inRow || cells[0].Length != 0)
      {
        if (inRow) break;
        continue;
      }

      parts.Add(cells[^1]);
    }

    string.Join(' ', parts.Where(part => part.Length != 0)).ShouldBe("Serve the routes as MCP tools over stdio");
  }

  internal static void WriteViaTerminal(ITerminal terminal) => terminal.WriteLine("via terminal");

  private static EndpointCapability Endpoint(string pattern, IReadOnlyList<string>? literalWords) => new()
  {
    Pattern = pattern,
    GroupPath = [],
    Kind = EndpointKind.Command,
    LiteralWords = literalWords,
    Parameters = [],
    Options = []
  };

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }

  private static bool IsError(JsonElement result) =>
    result.TryGetProperty("isError", out JsonElement isError) && isError.GetBoolean();

  private static string Text(JsonElement result) =>
    string.Join("\n", result.GetProperty("content").EnumerateArray().Select(c => c.GetProperty("text").GetString()));
}

internal sealed class McpRecordingForwarder(NuruForwardResult? nuruForwardResult) : INuruRouteForwarder
{
  public List<NuruForwardRequest> Requests { get; } = [];

  public Task<NuruForwardResult> ForwardAsync(NuruApp nuruApp, NuruForwardRequest nuruForwardRequest, CancellationToken cancellationToken)
  {
    Requests.Add(nuruForwardRequest);
    return Task.FromResult(nuruForwardResult ?? NuruForwardResult.RunHere());
  }
}

internal sealed class RawMcpSession : IAsyncDisposable
{
  private readonly Pipe ToServerPipe = new();
  private readonly Pipe ToClientPipe = new();
  private readonly StreamWriter StreamWriter;
  private readonly StreamReader StreamReader;
  private readonly Task ServerTask;
  private int NextId;

  public RawMcpSession(NuruApp nuruApp, NuruMcpHostOptions nuruMcpHostOptions)
  {
    ServerTask = Task.Run(() => NuruMcpServer.RunAsync(nuruApp, ToServerPipe.Reader.AsStream(), ToClientPipe.Writer.AsStream(), nuruMcpHostOptions));
    StreamWriter = new StreamWriter(ToServerPipe.Writer.AsStream()) { AutoFlush = true, NewLine = "\n" };
    StreamReader = new StreamReader(ToClientPipe.Reader.AsStream());
  }

  public async Task<JsonElement> InitializeAsync()
  {
    JsonElement result = await RequestAsync(
      "initialize",
      """{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"mh-test","version":"1.0.0"}}""");
    await StreamWriter.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
    return result;
  }

  public async Task<JsonElement> RequestAsync(string method, string paramsJson)
  {
    int id = ++NextId;
    await StreamWriter.WriteLineAsync($$"""{"jsonrpc":"2.0","id":{{id}},"method":"{{method}}","params":{{paramsJson}}}""");

    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(30));
    while (true)
    {
      string? line = await StreamReader.ReadLineAsync(timeoutCancellationTokenSource.Token) ?? throw new InvalidOperationException("Server closed the stream.");
      using JsonDocument messageJsonDocument = JsonDocument.Parse(line);
      if (!messageJsonDocument.RootElement.TryGetProperty("id", out JsonElement responseId) || responseId.ValueKind != JsonValueKind.Number || responseId.GetInt32() != id)
        continue;

      if (messageJsonDocument.RootElement.TryGetProperty("error", out JsonElement error))
        throw new InvalidOperationException($"JSON-RPC error: {error}");

      return messageJsonDocument.RootElement.GetProperty("result").Clone();
    }
  }

  public async ValueTask DisposeAsync()
  {
    await ToServerPipe.Writer.CompleteAsync();
    await ServerTask.WaitAsync(TimeSpan.FromSeconds(10));
    await ToClientPipe.Reader.CompleteAsync();
    await StreamWriter.DisposeAsync();
    StreamReader.Dispose();
  }
}

[Operation("mh-get-symbol", Description = "Look up a symbol", Details = "Use the full name.\nCase matters.", Group = "mh-symbols.read")]
public sealed class MhSymbolQuery : IQuery<string>
{
  public string Name { get; set; } = "";

  public sealed class Handler : IRequestHandler<MhSymbolQuery, string>
  {
    public ValueTask<string> Handle(MhSymbolQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      return ValueTask.FromResult($"symbol:{query.Name}");
    }
  }
}

[NuruRoute("mh-problem")]
public sealed class MhProblemQuery : IQuery<OneOf<string, SharedProblemDetails>>
{
  [Option("fail", Description = "Return a problem")]
  public bool Fail { get; set; }

  public sealed class Handler : IRequestHandler<MhProblemQuery, OneOf<string, SharedProblemDetails>>
  {
    public ValueTask<OneOf<string, SharedProblemDetails>> Handle(MhProblemQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      OneOf<string, SharedProblemDetails> outcome = query.Fail
        ? new SharedProblemDetails { Type = "https://example.test/mh", Title = "Bad input", Status = 17, Detail = "too small" }
        : "ok";
      return ValueTask.FromResult(outcome);
    }
  }
}
}
