#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj

#region Purpose
// Pins how a typed ID (a type with its own [JsonConverter] that writes a string, plus IParsable<TSelf>) is
// published in a JSON member schema (task 526): {"type":"string"}, with "format":"uuid" when it wraps a
// Guid, at the member root, nested in an object, as array items, as dictionary values, and nullable. The
// typed IDs here have the shape the timewarp-architecture typed-ID generator emits; the tests do not
// reference that generator. The same typed IDs bind through --json-args and McpHost arguments.
#endregion

#region Design
// A typed ID wrapping a Guid is a string with a uuid format; one that does not wrap a Guid is a string with no
// format. The stand-in types are shaped like the typed-ID generator's output: a Guid Value, a converter that writes the
// Guid string, and IParsable.
// The same schema must come out of --capabilities (the option's own schema) and the McpHost inputSchema (with the
// member description).
// A nullable struct member accepts null; nested in an object, the description is kept and nullable struct and nullable
// reference members add null. Arrays and dictionary values of typed IDs get string items.
// A string-enum converter still publishes its names.
// RunAsync is intercepted on an app built in the calling method, so this app is built there.
// A typed ID member takes a JSON string, not an object; a value it does not parse is a bind error, not a crash.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.TypedIdSchema
{
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using TimeWarp.Contracts;
using TimeWarp.Nuru;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostTypedIdSchemaTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostTypedIdSchemaTests>();

  private const string OwnerId = "6f1c1c2e-3b7a-4d38-9c1e-0a7b9f6d2e11";
  private const string MemberId = "0d9f8a52-6c4e-4f0b-8a8e-5b2f3c1d7e90";

  private static NuruApp CreateApp(TestTerminal testTerminal) =>
    NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("tid-app")
      .Map<TidAssignCommand>()
      .Build();

  public static async Task Should_publish_a_top_level_typed_id_as_a_uuid_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    OptionCapability ownerOptionCapability = Option(nuruApp, "Owner");
    JsonElement ownerSchema = ownerOptionCapability.Schema!.Value;
    ownerSchema.GetProperty("type").GetString().ShouldBe("string");
    ownerSchema.GetProperty("format").GetString().ShouldBe("uuid");

    TypeNames(Option(nuruApp, "Reviewer").Schema!.Value).ShouldBe(["string", "null"]);

    JsonElement properties = Schema(nuruApp).GetProperty("properties");
    TypeNames(properties.GetProperty("Owner")).ShouldBe(["string"]);
    properties.GetProperty("Owner").GetProperty("format").GetString().ShouldBe("uuid");
    properties.GetProperty("Owner").GetProperty("description").GetString().ShouldBe("Who owns the group");
    TypeNames(properties.GetProperty("Reviewer")).ShouldBe(["string", "null"]);
    await Task.CompletedTask;
  }

  public static async Task Should_publish_typed_ids_nested_in_arrays_objects_and_dictionaries()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    JsonElement properties = Schema(nuruApp).GetProperty("properties");

    JsonElement members = properties.GetProperty("Members");
    members.GetProperty("type").GetString().ShouldBe("array");
    members.GetProperty("description").GetString().ShouldBe("Members to add. Default: [].");
    JsonElement item = members.GetProperty("items");
    TypeNames(item).ShouldBe(["string"]);
    item.GetProperty("format").GetString().ShouldBe("uuid");

    JsonElement details = properties.GetProperty("Details");
    TypeNames(details).ShouldBe(["object", "null"]);
    JsonElement nested = details.GetProperty("properties");
    JsonElement approver = nested.GetProperty("Approver");
    TypeNames(approver).ShouldBe(["string"]);
    approver.GetProperty("format").GetString().ShouldBe("uuid");
    approver.GetProperty("description").GetString().ShouldBe("Who approved");
    TypeNames(nested.GetProperty("Backup")).ShouldBe(["string", "null"]);

    JsonElement slug = nested.GetProperty("Slug");
    TypeNames(slug).ShouldBe(["string", "null"]);
    slug.TryGetProperty("format", out _).ShouldBeFalse();

    JsonElement watchers = nested.GetProperty("Watchers");
    watchers.GetProperty("type").GetString().ShouldBe("array");
    TypeNames(watchers.GetProperty("items")).ShouldBe(["string"]);
    JsonElement aliases = nested.GetProperty("Aliases");
    TypeNames(aliases.GetProperty("additionalProperties")).ShouldBe(["string"]);
    aliases.GetProperty("additionalProperties").GetProperty("format").GetString().ShouldBe("uuid");

    string[] roles = [.. nested.GetProperty("Role").GetProperty("enum").EnumerateArray().Select(v => v.GetString()!)];
    roles.ShouldBe(["Viewer", "Editor"]);
    await Task.CompletedTask;
  }

  public static async Task Should_bind_typed_ids_through_json_args_and_mcp_arguments()
  {
    string json = $$$"""
      {"Owner":"{{{OwnerId}}}","Members":["{{{MemberId}}}"],"Details":{"Approver":"{{{MemberId}}}","Slug":"blue","Watchers":["{{{OwnerId}}}"],"Aliases":{"lead":"{{{OwnerId}}}"},"Role":"Editor"}}
      """;
    string expected = $"owner:{OwnerId}|reviewer:none|members:{MemberId}|approver:{MemberId}|slug:blue|watchers:1|aliases:1|role:Editor";

    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("tid-app")
      .Map<TidAssignCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tid-assign", "--json-args", json]);
    exitCode.ShouldBe(0, testTerminal.ErrorOutput + testTerminal.Output);
    testTerminal.Output.ShouldContain(expected);

    NuruMcpToolInvoker nuruMcpToolInvoker = new(nuruApp);
    CallToolResult callToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp), Args(json));
    callToolResult.IsError.ShouldBe(false, Text(callToolResult));
    Text(callToolResult).ShouldBe(expected);

    CallToolResult wrongKindCallToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp), Args("{\"Owner\":{\"Value\":\"" + OwnerId + "\"}}"));
    wrongKindCallToolResult.IsError.ShouldBe(true);
    Text(wrongKindCallToolResult).ShouldContain("Expected string");

    CallToolResult rejectedCallToolResult = await nuruMcpToolInvoker.CallAsync(Endpoint(nuruApp), Args("""{"Owner":"not-a-guid"}"""));
    rejectedCallToolResult.IsError.ShouldBe(true);
  }

  private static EndpointCapability Endpoint(NuruApp nuruApp) =>
    nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "tid-assign" || endpointCapability.Pattern.StartsWith("tid-assign ", StringComparison.Ordinal));

  private static OptionCapability Option(NuruApp nuruApp, string name) =>
    Endpoint(nuruApp).Options.Single(optionCapability => optionCapability.Name == name);

  private static JsonElement Schema(NuruApp nuruApp) =>
    NuruMcpToolCatalog.CreateInputSchema(Endpoint(nuruApp));

  private static string[] TypeNames(JsonElement schema)
  {
    JsonElement type = schema.GetProperty("type");
    return type.ValueKind == JsonValueKind.Array ? [.. type.EnumerateArray().Select(v => v.GetString()!)] : [type.GetString()!];
  }

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));
}

[JsonConverter(typeof(TidPrincipalIdJsonConverter))]
public readonly record struct TidPrincipalId(Guid Value) : ISpanParsable<TidPrincipalId>
{
  public override string ToString() => Value.ToString();

  public static TidPrincipalId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

  public static TidPrincipalId Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

  public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out TidPrincipalId result) =>
    TryParse(s.AsSpan(), provider, out result);

  public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TidPrincipalId result)
  {
    bool parsed = Guid.TryParse(s, provider, out Guid value);
    result = new TidPrincipalId(value);
    return parsed;
  }
}

public sealed class TidPrincipalIdJsonConverter : JsonConverter<TidPrincipalId>
{
  public override TidPrincipalId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
    TidPrincipalId.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out TidPrincipalId tidPrincipalId)
      ? tidPrincipalId
      : throw new JsonException("Not a principal id");

  public override void Write(Utf8JsonWriter writer, TidPrincipalId value, JsonSerializerOptions options)
  {
    ArgumentNullException.ThrowIfNull(writer);
    writer.WriteStringValue(value.Value);
  }
}

[JsonConverter(typeof(TidSlugJsonConverter))]
public sealed record TidSlug(string Value) : IParsable<TidSlug>
{
  public override string ToString() => Value;

  public static TidSlug Parse(string s, IFormatProvider? provider) => new(s);

  public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out TidSlug result)
  {
    result = s is null ? null : new TidSlug(s);
    return result is not null;
  }
}

public sealed class TidSlugJsonConverter : JsonConverter<TidSlug>
{
  public override TidSlug Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
    new(reader.GetString() ?? throw new JsonException("Not a slug"));

  public override void Write(Utf8JsonWriter writer, TidSlug value, JsonSerializerOptions options)
  {
    ArgumentNullException.ThrowIfNull(writer);
    ArgumentNullException.ThrowIfNull(value);
    writer.WriteStringValue(value.Value);
  }
}

[JsonConverter(typeof(JsonStringEnumConverter<TidRole>))]
public enum TidRole
{
  Viewer,
  Editor
}

public sealed class TidDetails
{
  [Description("Who approved")]
  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidPrincipalId Approver { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidPrincipalId? Backup { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidSlug? Slug { get; set; }

  public IReadOnlyList<TidPrincipalId> Watchers { get; set; } = [];

  public IReadOnlyDictionary<string, TidPrincipalId> Aliases { get; set; } = new Dictionary<string, TidPrincipalId>();

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidRole Role { get; set; }
}

[Operation("tid-assign", Description = "Assign members to a group")]
public sealed class TidAssignCommand : ICommand<string>
{
  [Description("Who owns the group")]
  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public required TidPrincipalId Owner { get; set; }

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidPrincipalId? Reviewer { get; set; }

  [Description("Members to add")]
  public IReadOnlyList<TidPrincipalId> Members { get; set; } = [];

  [TypeStemIdentifier("MCP tool input schema member name that the test asserts")]
  public TidDetails? Details { get; set; }

  public sealed class Handler : IRequestHandler<TidAssignCommand, string>
  {
    public ValueTask<string> Handle(TidAssignCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      _ = cancellationToken;
      TidDetails tidDetails = command.Details ?? new TidDetails();
      return ValueTask.FromResult(
        $"owner:{command.Owner}|reviewer:{command.Reviewer?.ToString() ?? "none"}|members:{string.Join(",", command.Members)}"
        + $"|approver:{tidDetails.Approver}|slug:{tidDetails.Slug?.Value ?? "none"}|watchers:{tidDetails.Watchers.Count}|aliases:{tidDetails.Aliases.Count}|role:{tidDetails.Role}");
    }
  }
}
}
