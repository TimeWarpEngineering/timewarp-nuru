#region Purpose
// JSON schema writers of NuruMcpToolCatalog: member, scalar and default rendering for tool input schemas.
#endregion

namespace TimeWarp.Nuru.McpHost;

public static partial class NuruMcpToolCatalog
{
  private static void WriteMemberSchema(
    Utf8JsonWriter utf8JsonWriter,
    string catalogType,
    bool isArray,
    string? description,
    string? defaultValue,
    IReadOnlyList<string>? allowedValues,
    JsonElement? schema)
  {
    if (schema is not null || catalogType.StartsWith(JsonTypePrefix, StringComparison.Ordinal))
    {
      WriteJsonMemberSchema(utf8JsonWriter, schema, description, defaultValue);
      return;
    }

    bool nullable = catalogType.EndsWith('?', StringComparison.Ordinal);
    bool typedArray = catalogType.EndsWith("[]", StringComparison.Ordinal);
    string itemType = typedArray ? catalogType[..^2] : catalogType;
    isArray = isArray || typedArray;
    string schemaType = GetJsonSchemaType(itemType);
    string? defaultJson = isArray ? null : DefaultJson(schemaType, defaultValue, allowedValues);

    utf8JsonWriter.WriteStartObject();

    if (isArray)
    {
      utf8JsonWriter.WriteString("type", "array");
      utf8JsonWriter.WritePropertyName("items");
      utf8JsonWriter.WriteStartObject();
      WriteScalarSchema(utf8JsonWriter, itemType, schemaType, nullable: false, allowedValues);
      utf8JsonWriter.WriteEndObject();
    }
    else
    {
      WriteScalarSchema(utf8JsonWriter, itemType, schemaType, nullable, allowedValues);
      if (defaultJson is not null)
      {
        utf8JsonWriter.WritePropertyName("default");
        utf8JsonWriter.WriteRawValue(defaultJson);
      }
    }

    WriteDescription(utf8JsonWriter, description, defaultJson);
    utf8JsonWriter.WriteEndObject();
  }

  private static void WriteJsonMemberSchema(Utf8JsonWriter utf8JsonWriter, JsonElement? schema, string? description, string? defaultValue)
  {
    utf8JsonWriter.WriteStartObject();

    if (schema is { ValueKind: JsonValueKind.Object } exported)
    {
      foreach (JsonProperty jsonProperty in exported.EnumerateObject())
      {
        if (jsonProperty.NameEquals("description") && !string.IsNullOrEmpty(description))
          continue;
        if (jsonProperty.NameEquals("default"))
          continue;
        jsonProperty.WriteTo(utf8JsonWriter);
      }
    }
    else
    {
      utf8JsonWriter.WritePropertyName("type");
      utf8JsonWriter.WriteStartArray();
      utf8JsonWriter.WriteStringValue("object");
      utf8JsonWriter.WriteStringValue("array");
      utf8JsonWriter.WriteEndArray();
    }

    string? defaultJson = JsonDefault(defaultValue);
    if (defaultJson is not null)
    {
      utf8JsonWriter.WritePropertyName("default");
      utf8JsonWriter.WriteRawValue(defaultJson);
    }

    WriteDescription(utf8JsonWriter, description, defaultJson);
    utf8JsonWriter.WriteEndObject();
  }

  private static void WriteDescription(Utf8JsonWriter utf8JsonWriter, string? description, string? defaultJson)
  {
    string? text = DescribeDefault(description, defaultJson);
    if (!string.IsNullOrEmpty(text))
      utf8JsonWriter.WriteString("description", text);
  }

  public static string? DescribeDefault(string? description, string? defaultJson)
  {
    string text = description?.Trim() ?? "";
    if (defaultJson is null)
      return text.Length == 0 ? null : text;

    string sentence = $"Default: {defaultJson}.";
    if (text.Length == 0)
      return sentence;

    return text[^1] is '.' or '!' or '?' ? $"{text} {sentence}" : $"{text}. {sentence}";
  }

  private static void WriteScalarSchema(Utf8JsonWriter utf8JsonWriter, string catalogType, string schemaType, bool nullable, IReadOnlyList<string>? allowedValues)
  {
    if (nullable)
    {
      utf8JsonWriter.WritePropertyName("type");
      utf8JsonWriter.WriteStartArray();
      utf8JsonWriter.WriteStringValue(schemaType);
      utf8JsonWriter.WriteStringValue("null");
      utf8JsonWriter.WriteEndArray();
    }
    else
    {
      utf8JsonWriter.WriteString("type", schemaType);
    }

    string? format = NormalizeTypeName(catalogType) switch
    {
      "guid" => "uuid",
      "datetime" or "datetimeoffset" => "date-time",
      "dateonly" => "date",
      "timeonly" => "time",
      "uri" => "uri",
      _ => null
    };

    if (format is not null && schemaType == "string")
      utf8JsonWriter.WriteString("format", format);

    if (allowedValues is { Count: > 0 })
    {
      utf8JsonWriter.WritePropertyName("enum");
      utf8JsonWriter.WriteStartArray();
      foreach (string value in allowedValues)
        utf8JsonWriter.WriteStringValue(value);
      if (nullable)
        utf8JsonWriter.WriteNullValue();
      utf8JsonWriter.WriteEndArray();
    }
  }

  private static string? DefaultJson(string schemaType, string? defaultValue, IReadOnlyList<string>? allowedValues)
  {
    if (defaultValue is null || defaultValue == "null")
      return null;

    string literal = defaultValue.Trim();
    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      switch (schemaType)
      {
        case "integer" when long.TryParse(literal.TrimEnd('L', 'l', 'U', 'u'), NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer):
          utf8JsonWriter.WriteNumberValue(integer);
          break;
        case "number" when double.TryParse(literal.TrimEnd('M', 'm', 'F', 'f', 'D', 'd'), NumberStyles.Float, CultureInfo.InvariantCulture, out double number):
          utf8JsonWriter.WriteNumberValue(number);
          break;
        case "boolean" when bool.TryParse(literal, out bool boolean):
          utf8JsonWriter.WriteBooleanValue(boolean);
          break;
        case "string":
          utf8JsonWriter.WriteStringValue(StringDefault(literal, allowedValues));
          break;
        default:
          return null;
      }
    }

    return Encoding.UTF8.GetString(arrayBufferWriter.WrittenSpan);
  }

  private static string? JsonDefault(string? defaultValue)
  {
    if (string.IsNullOrWhiteSpace(defaultValue))
      return null;

    try
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(defaultValue);
      return jsonDocument.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array
        ? jsonDocument.RootElement.GetRawText()
        : null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string StringDefault(string literal, IReadOnlyList<string>? allowedValues)
  {
    if (literal.Length >= 2 && ((literal[0] == '"' && literal[^1] == '"') || (literal[0] == '\'' && literal[^1] == '\'')))
    {
      string unquoted = literal[1..^1];
      return unquoted.Contains('\\', StringComparison.Ordinal) ? Regex.Unescape(unquoted) : unquoted;
    }

    int dot = literal.LastIndexOf('.', StringComparison.Ordinal);
    if (allowedValues is { Count: > 0 } && !allowedValues.Contains(literal) && dot >= 0 && allowedValues.Contains(literal[(dot + 1)..]))
      return literal[(dot + 1)..];

    return literal;
  }

  private static string NormalizeTypeName(string catalogType)
  {
    string name = catalogType.Trim().TrimEnd('?');
    if (name.StartsWith("global::", StringComparison.Ordinal))
      name = name["global::".Length..];
    if (name.StartsWith("System.", StringComparison.Ordinal))
      name = name["System.".Length..];
    if (name.StartsWith("Numerics.", StringComparison.Ordinal))
      name = name["Numerics.".Length..];
    return name.ToLowerInvariant();
  }

  private static string Sanitize(string name)
  {
    StringBuilder stringBuilder = new(name.Length);
    foreach (char c in name)
    {
      stringBuilder.Append(char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.' ? c : '_');
    }

    return stringBuilder.ToString();
  }
}
