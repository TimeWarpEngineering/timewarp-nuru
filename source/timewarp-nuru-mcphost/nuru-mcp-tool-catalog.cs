#region Purpose
// Project the Nuru capabilities catalog onto MCP tool definitions: name, description, input schema, annotations.
#endregion

#region Design
// Pure functions over CapabilitiesResponse, no app types and no reflection, so tools/list is the same
// contract --capabilities prints. Schema keys are the catalog names (the --json-args keys) and JSON types
// are the kinds the generated binder accepts: integers and floats as numbers, bool as boolean, a repeated
// option or catch-all as an array, everything else (enums, Guid, dates, converters) as string. A member
// that binds as one JSON value uses the schema the catalog carries for it (exported from the binder's
// type), and is an object or array when the catalog has none.
// additionalProperties is false because the binder rejects unknown keys.
// Defaults: both the JSON default keyword and "Default: X." at the end of the description. Codex drops
// default when it converts a schema for the model; Claude Code and Grok keep both.
// Annotations come from the catalog (kind, destructive, openWorld, title); a per-tool entry in
// NuruMcpHostOptions.ToolAnnotations overrides each hint it sets; destructive and openWorld hints are
// only what the route declares, never inferred. Query is read-only and idempotent, IdempotentCommand
// idempotent, Command neither, Unspecified no hints.
// CreateTools: tool names are unique; a route whose name is taken gets _2, _3 and so on in catalog
// order, and the override lookup uses the final name. GetToolName: only the literal words of the
// pattern count (parameters and options are skipped); the route-group prefix is already in the pattern,
// and groupPath is metadata that never adds words; characters outside A-Z a-z 0-9 _ - . become _; a
// route with no literal words is named default.
// CreateInputSchema: a flag option is boolean, binds false when its key is absent, and is never
// required. Option and parameter descriptions are published as written; a type schema's own
// description yields to the member's description.
// CreateInstructions: the app description then the options Instructions, blank line between, null when
// both are empty.
// A JSON member publishes a default only when the catalog initializer text is itself a JSON object or
// array; scalar defaults come from the C# initializer text (quoted strings, numeric suffixes, enum
// member names when they are allowed values).
#endregion

namespace TimeWarp.Nuru.McpHost;

public sealed record NuruMcpToolDefinition(Tool Tool, EndpointCapability Endpoint);

public static partial class NuruMcpToolCatalog
{
  private const string JsonTypePrefix = "json ";

  public static IReadOnlyList<NuruMcpToolDefinition> CreateTools(CapabilitiesResponse catalog, NuruMcpHostOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(catalog);
    options ??= new NuruMcpHostOptions();

    CapabilitiesResponse published = string.IsNullOrEmpty(options.GroupFilter)
      ? catalog
      : catalog.FilterByGroup(options.GroupFilter);

    HashSet<string> names = [with(StringComparer.Ordinal)];
    List<NuruMcpToolDefinition> tools = [];

    foreach (EndpointCapability endpoint in published.Endpoints)
    {
      string baseName = GetToolName(endpoint, options.ToolNameSeparator);
      string name = baseName;
      for (int suffix = 2; !names.Add(name); suffix++)
      {
        name = $"{baseName}_{suffix.ToString(CultureInfo.InvariantCulture)}";
      }

      ToolAnnotations annotations = CreateAnnotations(endpoint);
      if (options.ToolAnnotations.TryGetValue(name, out ToolAnnotations? overrides))
        annotations = MergeAnnotations(annotations, overrides);

      Tool tool = new()
      {
        Name = name,
        Title = annotations.Title,
        Description = endpoint.Description,
        InputSchema = CreateInputSchema(endpoint),
        Annotations = annotations
      };

      tools.Add(new NuruMcpToolDefinition(tool, endpoint));
    }

    return tools;
  }

  public static string GetToolName(EndpointCapability endpoint, string separator = NuruMcpHostOptions.DefaultToolNameSeparator)
  {
    ArgumentNullException.ThrowIfNull(endpoint);
    ArgumentNullException.ThrowIfNull(separator);

    List<string> words = [];
    foreach (string token in endpoint.Pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
      if (token.StartsWith('{', StringComparison.Ordinal) || token.StartsWith('-', StringComparison.Ordinal))
        continue;

      words.Add(token);
    }

    if (words.Count == 0)
      return NuruMcpHostOptions.DefaultRouteToolName;

    return Sanitize(string.Join(separator, words));
  }

  public static JsonElement CreateInputSchema(EndpointCapability endpoint)
  {
    ArgumentNullException.ThrowIfNull(endpoint);

    ArrayBufferWriter<byte> buffer = new();
    using (Utf8JsonWriter writer = new(buffer))
    {
      writer.WriteStartObject();
      writer.WriteString("type", "object");
      writer.WritePropertyName("properties");
      writer.WriteStartObject();

      List<string> required = [];

      foreach (ParameterCapability parameter in endpoint.Parameters)
      {
        writer.WritePropertyName(parameter.Name);
        WriteMemberSchema(writer, parameter.Type, isArray: parameter.IsCatchAll, parameter.Description, parameter.DefaultValue, parameter.AllowedValues, schema: null);
        if (parameter.Required)
          required.Add(parameter.Name);
      }

      foreach (OptionCapability option in endpoint.Options)
      {
        writer.WritePropertyName(option.Name);
        string type = option.IsFlag ? "bool" : option.Type;
        string? defaultValue = option.IsFlag ? option.DefaultValue ?? "false" : option.DefaultValue;
        WriteMemberSchema(writer, type, isArray: option.IsRepeated, option.Description, defaultValue, option.AllowedValues, option.Schema);
        if (option.Required && !option.IsFlag)
          required.Add(option.Name);
      }

      writer.WriteEndObject();

      if (required.Count > 0)
      {
        writer.WritePropertyName("required");
        writer.WriteStartArray();
        foreach (string name in required)
          writer.WriteStringValue(name);
        writer.WriteEndArray();
      }

      writer.WriteBoolean("additionalProperties", false);
      writer.WriteEndObject();
    }

    using JsonDocument document = JsonDocument.Parse(buffer.WrittenMemory);
    return document.RootElement.Clone();
  }

  public static ToolAnnotations CreateAnnotations(EndpointCapability endpoint)
  {
    ArgumentNullException.ThrowIfNull(endpoint);

    (bool? readOnly, bool? idempotent) = endpoint.Kind switch
    {
      EndpointKind.Query => (true, true),
      EndpointKind.IdempotentCommand => (false, true),
      EndpointKind.Command => (false, false),
      _ => ((bool?)null, (bool?)null)
    };

    return new ToolAnnotations
    {
      Title = endpoint.Title,
      ReadOnlyHint = readOnly,
      IdempotentHint = idempotent,
      DestructiveHint = endpoint.Destructive,
      OpenWorldHint = endpoint.OpenWorld
    };
  }

  public static ToolAnnotations MergeAnnotations(ToolAnnotations derived, ToolAnnotations overrides)
  {
    ArgumentNullException.ThrowIfNull(derived);
    ArgumentNullException.ThrowIfNull(overrides);

    return new ToolAnnotations
    {
      Title = overrides.Title ?? derived.Title,
      ReadOnlyHint = overrides.ReadOnlyHint ?? derived.ReadOnlyHint,
      IdempotentHint = overrides.IdempotentHint ?? derived.IdempotentHint,
      DestructiveHint = overrides.DestructiveHint ?? derived.DestructiveHint,
      OpenWorldHint = overrides.OpenWorldHint ?? derived.OpenWorldHint
    };
  }

  public static string? CreateInstructions(CapabilitiesResponse catalog, NuruMcpHostOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(catalog);

    string[] parts =
    [
      .. new[] { catalog.Description, options?.Instructions }
        .Where(p => !string.IsNullOrWhiteSpace(p))
        .Select(p => p!.Trim())
    ];

    return parts.Length == 0 ? null : string.Join("\n\n", parts);
  }

  public static string GetJsonSchemaType(string catalogType)
  {
    ArgumentNullException.ThrowIfNull(catalogType);

    return NormalizeTypeName(catalogType) switch
    {
      "int" or "long" or "short" or "byte" or "sbyte" or "uint" or "ulong" or "ushort"
        or "int16" or "int32" or "int64" or "uint16" or "uint32" or "uint64" or "biginteger" => "integer",
      "double" or "float" or "single" or "decimal" or "half" => "number",
      "bool" or "boolean" => "boolean",
      _ => "string"
    };
  }
}
