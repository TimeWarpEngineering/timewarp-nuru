#region Purpose
// JSON converter that serializes exceptions without touching reflection-based properties such as
// TargetSite.
#endregion

#region Design
// Write-only by design: exceptions are emitted for diagnostics, never read back. It skips
// TargetSite (reflection, not AOT-safe) and also HResult, Data, HelpLink and Source, whose
// content is either arbitrary or unhelpful in CLI output. Parse and semantic errors of a
// PatternException serialize through NuruJsonSerializerContext's type info, never reflection.
// Public because the context references it by type in its source-generation options.
// Write includes inner exceptions recursively and the diagnostic properties of PatternException; Read throws
// NotSupportedException.
#endregion

namespace TimeWarp.Nuru;

public class SafeExceptionConverter : JsonConverter<Exception>
{
  public override Exception Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    => throw new NotSupportedException("Exception deserialization is not supported");

  [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
      Justification = "Using source-generated context for ParseError and SemanticError types which are known at compile time")]
  [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode",
      Justification = "ParseError and SemanticError are registered in NuruJsonSerializerContext")]
  public override void Write(Utf8JsonWriter writer, Exception value, JsonSerializerOptions options)
  {
    ArgumentNullException.ThrowIfNull(writer);
    ArgumentNullException.ThrowIfNull(value);

    writer.WriteStartObject();

    writer.WriteString("type", value.GetType().Name);
    writer.WriteString("message", value.Message);

    if (value.StackTrace is not null)
    {
      writer.WriteString("stackTrace", value.StackTrace);
    }

    if (value.InnerException is not null)
    {
      writer.WritePropertyName("innerException");
      Write(writer, value.InnerException, options);
    }

    if (value is PatternException patternEx)
    {
      writer.WriteString("routePattern", patternEx.RoutePattern);

      if (patternEx.ParseErrors?.Count > 0)
      {
        writer.WritePropertyName("parseErrors");
        JsonSerializer.Serialize(writer, patternEx.ParseErrors, NuruJsonSerializerContext.Default.IReadOnlyListParseError);
      }

      if (patternEx.SemanticErrors?.Count > 0)
      {
        writer.WritePropertyName("semanticErrors");
        JsonSerializer.Serialize(writer, patternEx.SemanticErrors, NuruJsonSerializerContext.Default.IReadOnlyListSemanticError);
      }
    }

    writer.WriteEndObject();
  }
}
