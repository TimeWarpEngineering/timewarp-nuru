#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj

#region Purpose
// Pins McpHost schema fidelity (task 508-015): a JSON member publishes the schema of the type its binder
// deserializes into, contracts carry title and hints, defaults appear in the schema, and nullable members
// keep "null".
#endregion

#region Design
// An object array's items are the element's object schema with its required members.
// A string-enum converter publishes its names; nested objects nest.
// A nullable JSON member accepts null; a non-nullable one is published without null and the binder rejects null.
// The host override wins for every hint it sets; the rest stay derived.
// --capabilities builds the sample first, so the MCP launch that follows does not compile.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.SchemaFidelity
{
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using TimeWarp.Amuru;
using TimeWarp.Contracts;
using TimeWarp.Nuru;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostSchemaFidelityTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostSchemaFidelityTests>();

  private static NuruApp CreateApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("mf-app")
      .Map("mf-limit --count {count:int} --mode {mode?}").WithHandler((int count, string? mode) => $"{count}:{mode ?? "none"}").AsQuery().Done()
      .Map("mf-level --level {level:int?}").WithHandler((int? level) => level?.ToString(CultureInfo.InvariantCulture) ?? "none").AsQuery().Done()
      .Map<MfBatchQuery>()
      .Map<MfPurgeCommand>()
      .Map<MfAppendCommand>()
      .Map<MfPlainCommand>()
      .Build();
    return nuruApp;
  }

  public static async Task Should_publish_the_schema_of_json_members()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    JsonElement properties = Schema(nuruApp, "mf-batch").GetProperty("properties");

    JsonElement operations = properties.GetProperty("Operations");
    operations.GetProperty("type").GetString().ShouldBe("array");
    operations.GetProperty("description").GetString().ShouldBe("Operations to run in order");
    JsonElement item = operations.GetProperty("items");
    item.GetProperty("type").GetString().ShouldBe("object");
    item.GetProperty("properties").GetProperty("Tool").GetProperty("type").GetString().ShouldBe("string");
    item.GetProperty("properties").GetProperty("Tool").GetProperty("description").GetString().ShouldBe("Tool to call");
    item.GetProperty("properties").GetProperty("Weight").GetProperty("type").GetString().ShouldBe("number");
    item.GetProperty("required").EnumerateArray().Select(v => v.GetString()).ShouldBe(["Tool"]);

    string[] modes = [.. item.GetProperty("properties").GetProperty("Mode").GetProperty("enum").EnumerateArray().Select(v => v.GetString()!)];
    modes.ShouldBe(["Fast", "Thorough"]);
    JsonElement options = properties.GetProperty("Options");
    options.GetProperty("type").GetString().ShouldBe("object");
    options.GetProperty("properties").GetProperty("Limits").GetProperty("properties").GetProperty("Max").GetProperty("type").GetString().ShouldBe("integer");

    TypeNames(options).ShouldBe(["object"]);
    TypeNames(properties.GetProperty("Context")).ShouldBe(["object", "null"]);

    Required(Schema(nuruApp, "mf-batch")).ShouldBe(["Operations", "Options"]);
    await Task.CompletedTask;
  }

  public static async Task Should_bind_json_values_and_reject_json_in_a_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    EndpointCapability batchEndpointCapability = Endpoint(nuruApp, "mf-batch");
    NuruMcpToolInvoker nuruMcpToolInvoker = new(nuruApp);

    CallToolResult okCallToolResult = await nuruMcpToolInvoker.CallAsync(batchEndpointCapability, Args("""
      {"Operations":[{"Tool":"a","Weight":1.5,"Mode":"Thorough"},{"tool":"b"}],"Options":{"Limits":{"Max":3}},"Context":null}
      """));
    okCallToolResult.IsError.ShouldBe(false, Text(okCallToolResult));
    Text(okCallToolResult).ShouldBe("a:1.5:Thorough,b:0:Fast|max:3|context:none");

    CallToolResult asStringCallToolResult = await nuruMcpToolInvoker.CallAsync(batchEndpointCapability, Args("""{"Operations":"[{\"Tool\":\"a\"}]","Options":{}}"""));
    asStringCallToolResult.IsError.ShouldBe(true);
    Text(asStringCallToolResult).ShouldContain("wrong JSON type");
  }

  public static async Task Should_carry_contract_annotations_and_let_the_host_override_them()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    EndpointCapability purgeEndpointCapability = Endpoint(nuruApp, "mf-purge");
    purgeEndpointCapability.Destructive.ShouldBe(true);
    purgeEndpointCapability.OpenWorld.ShouldBe(true);
    purgeEndpointCapability.Title.ShouldBe("Purge the store");

    EndpointCapability appendEndpointCapability = Endpoint(nuruApp, "mf-append");
    appendEndpointCapability.Destructive.ShouldBe(false);
    appendEndpointCapability.OpenWorld.ShouldBe(false);
    appendEndpointCapability.Title.ShouldBeNull();

    EndpointCapability plainEndpointCapability = Endpoint(nuruApp, "mf-plain");
    plainEndpointCapability.Destructive.ShouldBeNull();
    plainEndpointCapability.OpenWorld.ShouldBeNull();
    plainEndpointCapability.Title.ShouldBeNull();

    IReadOnlyList<NuruMcpToolDefinition> tools = NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse);
    Tool purgeTool = tools.Single(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name == "mf-purge").Tool;
    purgeTool.Title.ShouldBe("Purge the store");
    purgeTool.Annotations!.Title.ShouldBe("Purge the store");
    purgeTool.Annotations.DestructiveHint.ShouldBe(true);
    purgeTool.Annotations.OpenWorldHint.ShouldBe(true);
    purgeTool.Annotations.ReadOnlyHint.ShouldBe(false);

    ToolAnnotations appendHintsToolAnnotations = tools.Single(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name == "mf-append").Tool.Annotations!;
    appendHintsToolAnnotations.DestructiveHint.ShouldBe(false);
    appendHintsToolAnnotations.OpenWorldHint.ShouldBe(false);

    ToolAnnotations plainHintsToolAnnotations = tools.Single(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name == "mf-plain").Tool.Annotations!;
    plainHintsToolAnnotations.DestructiveHint.ShouldBeNull();
    plainHintsToolAnnotations.OpenWorldHint.ShouldBeNull();
    plainHintsToolAnnotations.Title.ShouldBeNull();

    NuruMcpHostOptions nuruMcpHostOptions = new();
    nuruMcpHostOptions.ToolAnnotations["mf-purge"] = new ToolAnnotations { Title = "Wipe", OpenWorldHint = false };
    nuruMcpHostOptions.ToolAnnotations["mf-plain"] = new ToolAnnotations { DestructiveHint = true, IdempotentHint = true };
    IReadOnlyList<NuruMcpToolDefinition> overridden = NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse, nuruMcpHostOptions);

    Tool wipeTool = overridden.Single(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name == "mf-purge").Tool;
    wipeTool.Title.ShouldBe("Wipe");
    wipeTool.Annotations!.Title.ShouldBe("Wipe");
    wipeTool.Annotations.OpenWorldHint.ShouldBe(false);
    wipeTool.Annotations.DestructiveHint.ShouldBe(true);

    ToolAnnotations plainOverrideToolAnnotations = overridden.Single(nuruMcpToolDefinition => nuruMcpToolDefinition.Tool.Name == "mf-plain").Tool.Annotations!;
    plainOverrideToolAnnotations.DestructiveHint.ShouldBe(true);
    plainOverrideToolAnnotations.IdempotentHint.ShouldBe(true);
    plainOverrideToolAnnotations.ReadOnlyHint.ShouldBe(false);
    await Task.CompletedTask;
  }

  public static async Task Should_publish_defaults_in_the_keyword_and_the_description()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    JsonElement properties = Schema(nuruApp, "mf-plain").GetProperty("properties");

    JsonElement retries = properties.GetProperty("Retries");
    retries.GetProperty("default").GetInt32().ShouldBe(3);
    retries.GetProperty("description").GetString().ShouldBe("How many times to retry. Default: 3.");

    JsonElement label = properties.GetProperty("Label");
    label.GetProperty("default").GetString().ShouldBe("main");
    label.GetProperty("description").GetString().ShouldBe("Default: \"main\".");

    properties.GetProperty("Force").GetProperty("description").GetString().ShouldBe("Skip the prompt. Default: false.");

    NuruMcpToolCatalog.DescribeDefault("Count", "3").ShouldBe("Count. Default: 3.");
    NuruMcpToolCatalog.DescribeDefault("Count?", null).ShouldBe("Count?");
    NuruMcpToolCatalog.DescribeDefault(null, null).ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Should_keep_null_for_nullable_members_the_binder_accepts()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    JsonElement level = Schema(nuruApp, "mf-level").GetProperty("properties").GetProperty("level");
    TypeNames(level).ShouldBe(["integer", "null"]);

    NuruMcpToolInvoker nuruMcpToolInvoker = new(nuruApp);
    CallToolResult explicitNullCallToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp, "mf-level"), Args("""{"level":null}"""));
    explicitNullCallToolResult.IsError.ShouldBe(false, Text(explicitNullCallToolResult));
    Text(explicitNullCallToolResult).ShouldBe("none");

    CallToolResult omittedCallToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp, "mf-level"), Args("{}"));
    Text(omittedCallToolResult).ShouldBe("none");

    TypeNames(Schema(nuruApp, "mf-limit").GetProperty("properties").GetProperty("count")).ShouldBe(["integer"]);
    CallToolResult rejectedCallToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp, "mf-limit"), Args("""{"count":null}"""));
    rejectedCallToolResult.IsError.ShouldBe(true);
  }

  public static async Task Should_serve_the_contracts_sample_schema_and_call_it_over_stdio()
  {
    CommandOutput capabilitiesCommandOutput = await DotNet.Run()
      .WithTarget(RunTarget.File(SamplePath()))
      .WithArguments("--capabilities")
      .WithNoValidation()
      .CaptureAsync();
    capabilitiesCommandOutput.ExitCode.ShouldBe(0, capabilitiesCommandOutput.Stderr);

    StdioClientTransport stdioClientTransport = new(new StdioClientTransportOptions
    {
      Name = "calculator-contracts",
      Command = "dotnet",
      Arguments = ["run", SamplePath(), "--", "mcp"],
      ShutdownTimeout = TimeSpan.FromSeconds(10)
    });
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromMinutes(3));
    await using McpClient mcpClient = await McpClient.CreateAsync(stdioClientTransport, cancellationToken: timeoutCancellationTokenSource.Token);

    IList<McpClientTool> tools = await mcpClient.ListToolsAsync();
    Tool totalTool = tools.Single(mcpClientTool => mcpClientTool.Name == "calc_total").ProtocolTool;
    totalTool.Title.ShouldBe("Total numbers");
    totalTool.Annotations!.OpenWorldHint.ShouldBe(false);
    totalTool.Annotations.ReadOnlyHint.ShouldBe(true);

    JsonElement properties = totalTool.InputSchema.GetProperty("properties");
    JsonElement notes = properties.GetProperty("Notes");
    notes.GetProperty("type").GetString().ShouldBe("array");
    notes.GetProperty("items").GetProperty("properties").GetProperty("Label").GetProperty("type").GetString().ShouldBe("string");
    notes.GetProperty("default").GetArrayLength().ShouldBe(0);
    JsonElement format = properties.GetProperty("Format");
    TypeNames(format).ShouldBe(["object", "null"]);
    format.GetProperty("properties").GetProperty("Decimals").GetProperty("type").GetString().ShouldBe("integer");

    CallToolResult callToolResult = await mcpClient.CallToolAsync(new CallToolRequestParams
    {
      Name = "calc_total",
      Arguments = Args("""{"Values":[1,2],"Notes":[{"Label":"tax","Amount":1.5}],"Format":{"Decimals":1,"Prefix":"$"}}""")
    });
    callToolResult.IsError.ShouldBe(false, Text(callToolResult));
    Text(callToolResult).ShouldBe("total:$4.5|average:1.5|notes:1");
  }

  private static string SamplePath([CallerFilePath] string thisFile = "") =>
    Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "samples", "endpoints", "02-calculator-contracts", "calculator-contracts.cs"));

  private static EndpointCapability Endpoint(NuruApp nuruApp, string pattern) =>
    nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == pattern || endpointCapability.Pattern.StartsWith(pattern + " ", StringComparison.Ordinal));

  private static JsonElement Schema(NuruApp nuruApp, string pattern) =>
    NuruMcpToolCatalog.CreateInputSchema(Endpoint(nuruApp, pattern));

  private static string[] TypeNames(JsonElement schema)
  {
    JsonElement type = schema.GetProperty("type");
    return type.ValueKind == JsonValueKind.Array ? [.. type.EnumerateArray().Select(v => v.GetString()!)] : [type.GetString()!];
  }

  private static string[] Required(JsonElement schema) =>
    [.. schema.GetProperty("required").EnumerateArray().Select(v => v.GetString()!)];

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));
}

[JsonConverter(typeof(JsonStringEnumConverter<MfMode>))]
public enum MfMode
{
  Fast,
  Thorough
}

public sealed class MfOperation
{
  [Description("Tool to call")]
  public required string Tool { get; set; }

  public double Weight { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public MfMode Mode { get; set; }
}

public sealed class MfLimits
{
  public int Max { get; set; }
}

public sealed class MfOptions
{
  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public MfLimits Limits { get; set; } = new();
}

public sealed class MfContext
{
  public string Name { get; set; } = "";
}

[Operation("mf-batch", Description = "Run several operations")]
public sealed class MfBatchQuery : IQuery<string>
{
  [Description("Operations to run in order")]
  public required IReadOnlyList<MfOperation> Operations { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public required MfOptions Options { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public MfContext? Context { get; set; }

  public sealed class Handler : IRequestHandler<MfBatchQuery, string>
  {
    public ValueTask<string> Handle(MfBatchQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      string operations = string.Join(",", query.Operations.Select(mfOperation => $"{mfOperation.Tool}:{mfOperation.Weight.ToString(CultureInfo.InvariantCulture)}:{mfOperation.Mode}"));
      string max = query.Options.Limits.Max.ToString(CultureInfo.InvariantCulture);
      return ValueTask.FromResult($"{operations}|max:{max}|context:{query.Context?.Name ?? "none"}");
    }
  }
}

[Operation("mf-purge", Description = "Delete every stored entry", Title = "Purge the store")]
[Destructive]
[OpenWorld]
public sealed class MfPurgeCommand : ICommand<string>
{
  public sealed class Handler : IRequestHandler<MfPurgeCommand, string>
  {
    public ValueTask<string> Handle(MfPurgeCommand command, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult("purged");
    }
  }
}

[Operation("mf-append", Description = "Append an entry")]
[DisplayName("Append should not become the title")]
[Destructive(false)]
[OpenWorld(false)]
public sealed class MfAppendCommand : ICommand<string>
{
  public sealed class Handler : IRequestHandler<MfAppendCommand, string>
  {
    public ValueTask<string> Handle(MfAppendCommand command, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult("appended");
    }
  }
}

[Operation("mf-plain", Description = "A command with defaults", Title = "   ")]
[DisplayName("Plain display name")]
public sealed class MfPlainCommand : ICommand<string>
{
  [Description("How many times to retry")]
  public int Retries { get; set; } = 3;

  public string Label { get; set; } = "main";

  [Description("Skip the prompt")]
  public bool Force { get; set; } = false;

  public sealed class Handler : IRequestHandler<MfPlainCommand, string>
  {
    public ValueTask<string> Handle(MfPlainCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      _ = cancellationToken;
      return ValueTask.FromResult($"{command.Label}:{command.Retries.ToString(CultureInfo.InvariantCulture)}");
    }
  }
}
}
