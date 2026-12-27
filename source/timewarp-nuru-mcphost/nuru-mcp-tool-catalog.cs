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
// Tool descriptions join the route summary and operation Details with a blank line.
// When only one is present, it stands alone.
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
// Generated catalogs carry LiteralWords. LegacyWords keeps simple names compatible for older catalogs.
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

public sealed record NuruMcpToolDefinition(Tool Tool, EndpointCapability EndpointCapability);

public static partial class NuruMcpToolCatalog
{
  private const string JsonTypePrefix = "json ";

  public static IReadOnlyList<NuruMcpToolDefinition> CreateTools(CapabilitiesResponse catalogCapabilitiesResponse, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(catalogCapabilitiesResponse);
    nuruMcpHostOptions ??= new NuruMcpHostOptions();

    CapabilitiesResponse publishedCapabilitiesResponse = string.IsNullOrEmpty(nuruMcpHostOptions.GroupFilter)
      ? catalogCapabilitiesResponse
      : catalogCapabilitiesResponse.FilterByGroup(nuruMcpHostOptions.GroupFilter);

    HashSet<string> names = [with(StringComparer.Ordinal)];
    List<NuruMcpToolDefinition> tools = [];

    foreach (EndpointCapability endpointCapability in publishedCapabilitiesResponse.Endpoints)
    {
      string baseName = GetToolName(endpointCapability, nuruMcpHostOptions.ToolNameSeparator);
      string name = baseName;
      for (int suffix = 2; !names.Add(name); suffix++)
      {
        name = $"{baseName}_{suffix.ToString(CultureInfo.InvariantCulture)}";
      }

      ToolAnnotations toolAnnotations = CreateAnnotations(endpointCapability);
      if (nuruMcpHostOptions.ToolAnnotations.TryGetValue(name, out ToolAnnotations? overridesToolAnnotations))
        toolAnnotations = MergeAnnotations(toolAnnotations, overridesToolAnnotations);

      Tool tool = new()
      {
        Name = name,
        Title = toolAnnotations.Title,
        Description = ToolDescription(endpointCapability),
        InputSchema = CreateInputSchema(endpointCapability),
        Annotations = toolAnnotations
      };

      tools.Add(new NuruMcpToolDefinition(tool, endpointCapability));
    }

    return tools;
  }

  private static string? ToolDescription(EndpointCapability endpointCapability)
  {
    if (string.IsNullOrWhiteSpace(endpointCapability.Details))
      return endpointCapability.Description;

    return string.IsNullOrWhiteSpace(endpointCapability.Description)
      ? endpointCapability.Details
      : $"{endpointCapability.Description}\n\n{endpointCapability.Details}";
  }

  public static string GetToolName(EndpointCapability endpointCapability, string separator = NuruMcpHostOptions.DefaultToolNameSeparator)
  {
    ArgumentNullException.ThrowIfNull(endpointCapability);
    ArgumentNullException.ThrowIfNull(separator);

    IReadOnlyList<string> words = endpointCapability.LiteralWords ?? LegacyWords(endpointCapability.Pattern);
    if (words.Count == 0)
      return NuruMcpHostOptions.DefaultRouteToolName;

    return Sanitize(string.Join(separator, words));
  }

  private static List<string> LegacyWords(string pattern)
  {
    List<string> words = [];
    bool inParameter = false;
    foreach (string token in pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
      if (inParameter || token.StartsWith('{', StringComparison.Ordinal))
      {
        inParameter = !token.Contains('}', StringComparison.Ordinal);
        continue;
      }

      if (token.StartsWith('-', StringComparison.Ordinal))
      {
        if (token.Contains('|', StringComparison.Ordinal))
          break;
        continue;
      }

      words.Add(token);
    }

    return words;
  }

  public static JsonElement CreateInputSchema(EndpointCapability endpointCapability)
  {
    ArgumentNullException.ThrowIfNull(endpointCapability);

    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString("type", "object");
      utf8JsonWriter.WritePropertyName("properties");
      utf8JsonWriter.WriteStartObject();

      List<string> required = [];

      foreach (ParameterCapability parameterCapability in endpointCapability.Parameters)
      {
        utf8JsonWriter.WritePropertyName(parameterCapability.Name);
        WriteMemberSchema(utf8JsonWriter, parameterCapability.Type, isArray: parameterCapability.IsCatchAll, parameterCapability.Description, parameterCapability.DefaultValue, parameterCapability.AllowedValues, schema: null);
        if (parameterCapability.Required)
          required.Add(parameterCapability.Name);
      }

      foreach (OptionCapability optionCapability in endpointCapability.Options)
      {
        utf8JsonWriter.WritePropertyName(optionCapability.Name);
        string type = optionCapability.IsFlag ? "bool" : optionCapability.Type;
        string? defaultValue = optionCapability.IsFlag ? optionCapability.DefaultValue ?? "false" : optionCapability.DefaultValue;
        WriteMemberSchema(utf8JsonWriter, type, isArray: optionCapability.IsRepeated, optionCapability.Description, defaultValue, optionCapability.AllowedValues, optionCapability.Schema);
        if (optionCapability.Required && !optionCapability.IsFlag)
          required.Add(optionCapability.Name);
      }

      utf8JsonWriter.WriteEndObject();

      if (required.Count > 0)
      {
        utf8JsonWriter.WritePropertyName("required");
        utf8JsonWriter.WriteStartArray();
        foreach (string name in required)
          utf8JsonWriter.WriteStringValue(name);
        utf8JsonWriter.WriteEndArray();
      }

      utf8JsonWriter.WriteBoolean("additionalProperties", false);
      utf8JsonWriter.WriteEndObject();
    }

    using JsonDocument jsonDocument = JsonDocument.Parse(arrayBufferWriter.WrittenMemory);
    return jsonDocument.RootElement.Clone();
  }

  public static ToolAnnotations CreateAnnotations(EndpointCapability endpointCapability)
  {
    ArgumentNullException.ThrowIfNull(endpointCapability);

    (bool? readOnly, bool? idempotent) = endpointCapability.Kind switch
    {
      EndpointKind.Query => (true, true),
      EndpointKind.IdempotentCommand => (false, true),
      EndpointKind.Command => (false, false),
      _ => ((bool?)null, (bool?)null)
    };

    return new ToolAnnotations
    {
      Title = endpointCapability.Title,
      ReadOnlyHint = readOnly,
      IdempotentHint = idempotent,
      DestructiveHint = endpointCapability.Destructive,
      OpenWorldHint = endpointCapability.OpenWorld
    };
  }

  public static ToolAnnotations MergeAnnotations(ToolAnnotations derivedToolAnnotations, ToolAnnotations overridesToolAnnotations)
  {
    ArgumentNullException.ThrowIfNull(derivedToolAnnotations);
    ArgumentNullException.ThrowIfNull(overridesToolAnnotations);

    return new ToolAnnotations
    {
      Title = overridesToolAnnotations.Title ?? derivedToolAnnotations.Title,
      ReadOnlyHint = overridesToolAnnotations.ReadOnlyHint ?? derivedToolAnnotations.ReadOnlyHint,
      IdempotentHint = overridesToolAnnotations.IdempotentHint ?? derivedToolAnnotations.IdempotentHint,
      DestructiveHint = overridesToolAnnotations.DestructiveHint ?? derivedToolAnnotations.DestructiveHint,
      OpenWorldHint = overridesToolAnnotations.OpenWorldHint ?? derivedToolAnnotations.OpenWorldHint
    };
  }

  public static string? CreateInstructions(CapabilitiesResponse catalogCapabilitiesResponse, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(catalogCapabilitiesResponse);

    string[] parts =
    [
      .. new[] { catalogCapabilitiesResponse.Description, nuruMcpHostOptions?.Instructions }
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
