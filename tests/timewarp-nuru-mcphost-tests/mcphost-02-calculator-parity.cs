#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj

#region Purpose
// Pins that the calculator sample's `mcp` route, driven by a real MCP client over stdio, publishes the
// same contract its `--capabilities` prints (task 508-004): names, descriptions, members, types, required
// set, and allowed values.
#endregion

#region Design
// --capabilities builds the sample first, so the MCP launch that follows does not compile.
// The schema the server sends is the one the catalog projects to, and that projection is the catalog's members, member
// for member.
// factorial writes with Console.WriteLine; the host captures it into the result, off the protocol stream.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.CalculatorParity
{
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using TimeWarp.Amuru;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostCalculatorParityTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostCalculatorParityTests>();

  public static async Task Should_publish_the_capabilities_contract_as_tools()
  {
    CapabilitiesResponse catalogCapabilitiesResponse = await ReadCapabilitiesAsync();
    catalogCapabilitiesResponse.Endpoints.Count.ShouldBeGreaterThan(0);

    await using McpClient mcpClient = await StartMcpAsync();
    IList<McpClientTool> tools = await mcpClient.ListToolsAsync();

    mcpClient.ServerInfo.ShouldNotBeNull().Name.ShouldBe(catalogCapabilitiesResponse.Name);
    tools.Count.ShouldBe(catalogCapabilitiesResponse.Endpoints.Count);

    foreach (EndpointCapability endpointCapability in catalogCapabilitiesResponse.Endpoints)
    {
      string name = NuruMcpToolCatalog.GetToolName(endpointCapability);
      McpClientTool mcpClientTool = tools.Single(mcpClientTool => mcpClientTool.Name == name);
      Tool protocolTool = mcpClientTool.ProtocolTool;

      protocolTool.Description.ShouldBe(endpointCapability.Description);

      JsonElement.DeepEquals(protocolTool.InputSchema, NuruMcpToolCatalog.CreateInputSchema(endpointCapability)).ShouldBeTrue(name);

      JsonElement properties = protocolTool.InputSchema.GetProperty("properties");
      string[] members = [.. endpointCapability.Parameters.Select(parameterCapability => parameterCapability.Name), .. endpointCapability.Options.Select(optionCapability => optionCapability.Name)];
      properties.EnumerateObject().Select(jsonProperty => jsonProperty.Name).ShouldBe(members, name);

      string[] required =
      [
        .. endpointCapability.Parameters.Where(parameterCapability => parameterCapability.Required).Select(parameterCapability => parameterCapability.Name),
        .. endpointCapability.Options.Where(optionCapability => optionCapability.Required && !optionCapability.IsFlag).Select(optionCapability => optionCapability.Name)
      ];
      string[] schemaRequired = protocolTool.InputSchema.TryGetProperty("required", out JsonElement r)
        ? [.. r.EnumerateArray().Select(v => v.GetString()!)]
        : [];
      schemaRequired.ShouldBe(required, name);
      protocolTool.InputSchema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();

      foreach (ParameterCapability parameterCapability in endpointCapability.Parameters)
        AssertMember(properties.GetProperty(parameterCapability.Name), parameterCapability.Type, parameterCapability.IsCatchAll, parameterCapability.AllowedValues, $"{name}.{parameterCapability.Name}");

      foreach (OptionCapability optionCapability in endpointCapability.Options)
        AssertMember(properties.GetProperty(optionCapability.Name), optionCapability.IsFlag ? "bool" : optionCapability.Type, optionCapability.IsRepeated, optionCapability.AllowedValues, $"{name}.{optionCapability.Name}");

      ToolAnnotations toolAnnotations = protocolTool.Annotations!;
      toolAnnotations.ReadOnlyHint.ShouldBe(endpointCapability.Kind == EndpointKind.Query, name);
      toolAnnotations.IdempotentHint.ShouldBe(endpointCapability.Kind is EndpointKind.Query or EndpointKind.IdempotentCommand, name);
      toolAnnotations.DestructiveHint.ShouldBe(endpointCapability.Destructive, name);
    }
  }

  public static async Task Should_call_calculator_tools_over_stdio()
  {
    await ReadCapabilitiesAsync();
    await using McpClient mcpClient = await StartMcpAsync();

    CallToolResult addCallToolResult = await mcpClient.CallToolAsync(Call("add", """{"x":2,"y":3.5}"""));
    addCallToolResult.IsError.ShouldBe(false);
    Text(addCallToolResult).ShouldBe("5.5");

    CallToolResult factorialCallToolResult = await mcpClient.CallToolAsync(Call("factorial", """{"n":5}"""));
    factorialCallToolResult.IsError.ShouldBe(false);
    Text(factorialCallToolResult).ShouldBe("5! = 120");

    CallToolResult unknownCallToolResult = await mcpClient.CallToolAsync(Call("add", """{"x":2,"y":3,"z":4}"""));
    unknownCallToolResult.IsError.ShouldBe(true);
    Text(unknownCallToolResult).ShouldContain("Unknown key 'z'");

    CallToolResult statsCallToolResult = await mcpClient.CallToolAsync(Call("stats", """{"values":["1","2","3"]}"""));
    statsCallToolResult.IsError.ShouldBe(false);
    Text(statsCallToolResult).ShouldContain("\"sum\"", Case.Insensitive);
  }

  private static void AssertMember(JsonElement schema, string catalogType, bool isArray, IReadOnlyList<string>? allowedValues, string label)
  {
    JsonElement scalar = schema;
    if (isArray || catalogType.EndsWith("[]", StringComparison.Ordinal))
    {
      schema.GetProperty("type").GetString().ShouldBe("array", label);
      scalar = schema.GetProperty("items");
    }

    string expected = NuruMcpToolCatalog.GetJsonSchemaType(catalogType.Replace("[]", "", StringComparison.Ordinal));
    JsonElement type = scalar.GetProperty("type");
    string actual = type.ValueKind == JsonValueKind.Array ? type[0].GetString()! : type.GetString()!;
    actual.ShouldBe(expected, label);

    if (allowedValues is { Count: > 0 })
    {
      string[] values = [.. scalar.GetProperty("enum").EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!)];
      values.ShouldBe([.. allowedValues], label);
    }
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

  private static async Task<CapabilitiesResponse> ReadCapabilitiesAsync()
  {
    CommandOutput commandOutput = await DotNet.Run()
      .WithTarget(RunTarget.File(CalculatorPath()))
      .WithArguments("--capabilities")
      .WithNoValidation()
      .CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Stderr);
    return JsonSerializer.Deserialize(commandOutput.Stdout, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse)!;
  }

  private static async Task<McpClient> StartMcpAsync()
  {
    StdioClientTransport stdioClientTransport = new(new StdioClientTransportOptions
    {
      Name = "calculator",
      Command = "dotnet",
      Arguments = ["run", CalculatorPath(), "--", "mcp"],
      ShutdownTimeout = TimeSpan.FromSeconds(10)
    });
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromMinutes(3));
    return await McpClient.CreateAsync(stdioClientTransport, cancellationToken: timeoutCancellationTokenSource.Token);
  }

  private static string CalculatorPath([CallerFilePath] string thisFile = "") =>
    Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "samples", "endpoints", "02-calculator", "calculator.cs"));
}
}
