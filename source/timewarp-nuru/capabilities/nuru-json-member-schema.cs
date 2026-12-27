#region Purpose
// JSON Schema for a request member that binds as one JSON value, for the --capabilities catalog.
#endregion

#region Design
// The schema is exported from the JsonTypeInfo in the generated NuruJsonMemberContext, the same metadata
// the --json-args binder deserializes with, so names, required members (C# required, constructor
// parameters), nullable reference annotations and string-enum converters match what binds. The root is
// non-null unless the member is nullable: the binder rejects a JSON null for a non-nullable member.
// A [Description] on a nested property becomes its schema description. Generated capabilities code calls
// Create once per JSON member when the catalog is first built.
// The exporter cannot see what a custom converter writes and publishes that node with no type (an array of
// them gets no items). The generator passes the types whose own converter writes a string (a custom
// [JsonConverter] plus IParsable<TSelf>, such as typed IDs) as stringTypes, and the Guid-backed ones as
// uuidTypes. Those nodes publish {"type":"string"} (plus "format":"uuid"), and array items or dictionary
// values of those types are filled in. The generator finds them because this assembly is trim analyzed and
// cannot inspect interfaces by reflection. Only a node the exporter left untyped is rewritten. A nullable
// value type or a nullable property adds "null"; the member root takes nullable from the caller.
#endregion

namespace TimeWarp.Nuru;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class NuruJsonMemberSchema
{
  private static readonly JsonSchemaExporterOptions JsonSchemaExporterOptions = new()
  {
    TreatNullObliviousAsNonNullable = true,
    TransformSchemaNode = AddDescription
  };

  private const string UuidFormat = "uuid";

  public static JsonElement? Create(
    JsonSerializerContext jsonSerializerContext,
    Type type,
    bool nullable = false,
    IReadOnlyCollection<Type>? stringTypes = null,
    IReadOnlyCollection<Type>? uuidTypes = null)
  {
    ArgumentNullException.ThrowIfNull(jsonSerializerContext);
    ArgumentNullException.ThrowIfNull(type);

    if (jsonSerializerContext.GetTypeInfo(type) is not JsonTypeInfo jsonTypeInfo)
      return null;

    JsonSchemaExporterOptions jsonSchemaExporterOptions = JsonSchemaExporterOptions;
    if (stringTypes is { Count: > 0 })
    {
      StringTypes exporterStringTypes = new(stringTypes, uuidTypes ?? []);
      jsonSchemaExporterOptions = new JsonSchemaExporterOptions
      {
        TreatNullObliviousAsNonNullable = true,
        TransformSchemaNode = (jsonSchemaExporterContext, jsonNode) => AddDescription(jsonSchemaExporterContext, exporterStringTypes.Publish(jsonSchemaExporterContext, jsonNode))
      };
    }

    JsonNode schemaJsonNode = jsonTypeInfo.GetJsonSchemaAsNode(jsonSchemaExporterOptions);
    if (nullable && schemaJsonNode is JsonObject rootJsonObject)
      AddNull(rootJsonObject);

    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      schemaJsonNode.WriteTo(utf8JsonWriter);
    }

    using JsonDocument jsonDocument = JsonDocument.Parse(arrayBufferWriter.WrittenMemory);
    return jsonDocument.RootElement.Clone();
  }

  private static JsonNode AddDescription(JsonSchemaExporterContext jsonSchemaExporterContext, JsonNode schemaJsonNode)
  {
    ICustomAttributeProvider? customAttributeProvider = jsonSchemaExporterContext.PropertyInfo?.AttributeProvider;
    if (schemaJsonNode is JsonObject nodeJsonObject
        && !nodeJsonObject.ContainsKey("description")
        && customAttributeProvider?.GetCustomAttributes(typeof(DescriptionAttribute), inherit: true).FirstOrDefault() is DescriptionAttribute { Description.Length: > 0 } descriptionAttribute)
    {
      nodeJsonObject.Insert(0, "description", descriptionAttribute.Description);
    }

    return schemaJsonNode;
  }

  private static JsonObject StringSchema(bool uuid, bool nullable)
  {
    JsonObject schemaJsonObject = new() { ["type"] = nullable ? new JsonArray("string", "null") : "string" };
    if (uuid)
      schemaJsonObject["format"] = UuidFormat;

    return schemaJsonObject;
  }

  private sealed class StringTypes(IReadOnlyCollection<Type> strings, IReadOnlyCollection<Type> uuids)
  {
    public JsonNode Publish(JsonSchemaExporterContext jsonSchemaExporterContext, JsonNode schemaJsonNode)
    {
      Type type = jsonSchemaExporterContext.TypeInfo.Type;
      Type? underlyingType = Nullable.GetUnderlyingType(type);
      Type targetType = underlyingType ?? type;
      if (strings.Contains(targetType) && IsUntyped(schemaJsonNode))
      {
        bool nullable = underlyingType is not null || (!type.IsValueType && jsonSchemaExporterContext.PropertyInfo is { IsGetNullable: true });
        return StringSchema(uuids.Contains(targetType), nullable);
      }

      if (schemaJsonNode is JsonObject nodeJsonObject && jsonSchemaExporterContext.TypeInfo.ElementType is Type elementType)
      {
        Type? elementUnderlyingType = Nullable.GetUnderlyingType(elementType);
        Type elementTargetType = elementUnderlyingType ?? elementType;
        string key = jsonSchemaExporterContext.TypeInfo.Kind == JsonTypeInfoKind.Dictionary ? "additionalProperties" : "items";
        if (strings.Contains(elementTargetType) && (!nodeJsonObject.TryGetPropertyValue(key, out JsonNode? existingJsonNode) || existingJsonNode is null || IsUntyped(existingJsonNode)))
          nodeJsonObject[key] = StringSchema(uuids.Contains(elementTargetType), elementUnderlyingType is not null);
      }

      return schemaJsonNode;
    }

    private static bool IsUntyped(JsonNode schemaJsonNode) =>
      schemaJsonNode.GetValueKind() == JsonValueKind.True
      || (schemaJsonNode is JsonObject nodeJsonObject && !nodeJsonObject.ContainsKey("type") && !nodeJsonObject.ContainsKey("$ref") && !nodeJsonObject.ContainsKey("enum") && !nodeJsonObject.ContainsKey("anyOf") && !nodeJsonObject.ContainsKey("oneOf"));
  }

  private static void AddNull(JsonObject schemaJsonObject)
  {
    switch (schemaJsonObject["type"])
    {
      case JsonValue jsonValue when jsonValue.TryGetValue(out string? single) && single != "null":
        schemaJsonObject["type"] = new JsonArray(single, "null");
        break;
      case JsonArray typesJsonArray when !typesJsonArray.Any(jsonNode => jsonNode?.GetValue<string>() == "null"):
        typesJsonArray.Add((JsonNode)"null");
        break;
    }
  }
}
