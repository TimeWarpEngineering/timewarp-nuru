#region Purpose
// Run one MCP tools/call against a Nuru app: bind with the generated binder, invoke, render the CLI text.
#endregion

#region Design
// Strip only the renderer line ending from scalar content to preserve newlines in string values.
// Forward eligible calls first. Only RunHere permits a local attempt. Both paths map the same result:
// nonzero exits are tool errors, and only rendered output contributes to structured content. The
// catalog's return type distinguishes numbers and booleans from strings with the same spelling.
// NuruCallRunner owns binding, console capture, exclusive calls, rendering and problem handling.
#endregion

namespace TimeWarp.Nuru.McpHost;

public sealed class NuruMcpToolInvoker
{
  private readonly NuruCallRunner NuruCallRunner;
  private readonly NuruApp NuruApp;
  private readonly NuruMcpHostOptions NuruMcpHostOptions;

  public NuruMcpToolInvoker(NuruApp nuruApp, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    NuruApp = nuruApp;
    NuruMcpHostOptions = nuruMcpHostOptions?.Clone() ?? new NuruMcpHostOptions();
    NuruCallRunner = new(nuruApp, NuruMcpHostOptions.CaptureConsoleOutput, NuruMcpHostOptions.ExclusiveCalls, propagateCancellation: true);
  }

  public async Task<CallToolResult> CallAsync(
    EndpointCapability endpointCapability,
    IDictionary<string, JsonElement>? arguments,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(endpointCapability);

    using JsonDocument argumentsJsonDocument = ToJsonObject(arguments);

    if (endpointCapability.LocalOnly != true && NuruApp.NuruRouteForwarder is INuruRouteForwarder nuruRouteForwarder)
    {
      NuruForwardResult nuruForwardResult = await nuruRouteForwarder
        .ForwardAsync(NuruApp, NuruForwardRequest.ForInvoke(endpointCapability.Pattern, argumentsJsonDocument.RootElement), cancellationToken)
        .ConfigureAwait(false);
      if (nuruForwardResult.NuruForwardOutcome != NuruForwardOutcome.RunHere)
        return ToToolResult(endpointCapability, nuruForwardResult);
    }

    NuruForwardResult localNuruForwardResult = await NuruCallRunner
      .InvokeAsync(endpointCapability.Pattern, argumentsJsonDocument.RootElement, workingDirectory: null, cancellationToken)
      .ConfigureAwait(false);
    return ToToolResult(endpointCapability, localNuruForwardResult);
  }

  private CallToolResult ToToolResult(EndpointCapability endpointCapability, NuruForwardResult nuruForwardResult)
  {
    string stdout = nuruForwardResult.Output + nuruForwardResult.RenderedOutput;
    if (nuruForwardResult.ExitCode != 0)
    {
      string message = JoinNonEmpty(nuruForwardResult.ErrorOutput, stdout);
      return ErrorResult(message.Length > 0 ? message : $"Error: '{endpointCapability.Pattern}' exited with code {nuruForwardResult.ExitCode.ToString(CultureInfo.InvariantCulture)}.");
    }

    CallToolResult successCallToolResult = new() { Content = [], IsError = false };

    string text = TrimTrailingNewLine(stdout);
    if (text.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = text });

    string diagnostics = TrimTrailingNewLine(nuruForwardResult.ErrorOutput);
    if (diagnostics.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = diagnostics });

    if (NuruMcpHostOptions.NuruMcpContentFormat == NuruMcpContentFormat.Json)
    {
      string rendered = nuruForwardResult.RenderedOutput;
      successCallToolResult.StructuredContent = CreateStructuredContent(endpointCapability, rendered);
    }

    return successCallToolResult;
  }

  private static void ParseRenderedScalar(Utf8JsonWriter utf8JsonWriter, EndpointCapability endpointCapability, string text)
  {
    string typeName = (endpointCapability.ReturnType?.Name ?? "").TrimEnd('?');
    if (typeName.StartsWith("System.", StringComparison.Ordinal))
      typeName = typeName["System.".Length..];
    switch (typeName)
    {
      case "bool" or "Boolean" when bool.TryParse(text, out bool value): utf8JsonWriter.WriteBooleanValue(value); break;
      case "byte" or "sbyte" or "short" or "ushort" or "int" or "uint" or "long"
        or "Byte" or "SByte" or "Int16" or "UInt16" or "Int32" or "UInt32" or "Int64"
        when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value): utf8JsonWriter.WriteNumberValue(value); break;
      case "ulong" or "UInt64" when ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong value): utf8JsonWriter.WriteNumberValue(value); break;
      case "float" or "double" or "Single" or "Double"
        when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value): utf8JsonWriter.WriteNumberValue(value); break;
      case "decimal" or "Decimal" when decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value): utf8JsonWriter.WriteNumberValue(value); break;
      default: utf8JsonWriter.WriteStringValue(text); break;
    }
  }

  private static JsonElement? CreateStructuredContent(EndpointCapability endpointCapability, string text)
  {
    ReturnTypeKind? returnTypeKind = endpointCapability.ReturnType?.Kind;
    if (returnTypeKind == ReturnTypeKind.Unit || text.Length == 0)
      return null;

    if (returnTypeKind == ReturnTypeKind.Json)
    {
      try
      {
        using JsonDocument renderedJsonDocument = JsonDocument.Parse(text);
        return renderedJsonDocument.RootElement.ValueKind == JsonValueKind.Object
          ? renderedJsonDocument.RootElement.Clone()
          : Wrap(utf8JsonWriter => renderedJsonDocument.RootElement.WriteTo(utf8JsonWriter));
      }
      catch (JsonException)
      {
        return null;
      }
    }

    string scalar = text;
    if (text.EndsWith("\r\n", StringComparison.Ordinal))
      scalar = text[..^2];
    else if (text[^1] == '\n')
      scalar = text[..^1];

    return Wrap(utf8JsonWriter => ParseRenderedScalar(utf8JsonWriter, endpointCapability, scalar));
  }

  private static JsonElement Wrap(Action<Utf8JsonWriter> writeValue)
  {
    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WritePropertyName("result");
      writeValue(utf8JsonWriter);
      utf8JsonWriter.WriteEndObject();
    }

    using JsonDocument jsonDocument = JsonDocument.Parse(arrayBufferWriter.WrittenMemory);
    return jsonDocument.RootElement.Clone();
  }

  private static JsonDocument ToJsonObject(IDictionary<string, JsonElement>? arguments)
  {
    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      utf8JsonWriter.WriteStartObject();
      if (arguments is not null)
      {
        foreach (KeyValuePair<string, JsonElement> argumentKeyValuePair in arguments)
        {
          utf8JsonWriter.WritePropertyName(argumentKeyValuePair.Key);
          if (argumentKeyValuePair.Value.ValueKind == JsonValueKind.Undefined)
            utf8JsonWriter.WriteNullValue();
          else
            argumentKeyValuePair.Value.WriteTo(utf8JsonWriter);
        }
      }

      utf8JsonWriter.WriteEndObject();
    }

    return JsonDocument.Parse(arrayBufferWriter.WrittenMemory);
  }

  private static CallToolResult ErrorResult(string message) => new()
  {
    Content = [new TextContentBlock { Text = TrimTrailingNewLine(message) }],
    IsError = true
  };

  private static string JoinNonEmpty(string first, string second)
  {
    first = TrimTrailingNewLine(first);
    second = TrimTrailingNewLine(second);
    if (first.Length == 0)
      return second;
    if (second.Length == 0)
      return first;
    return first + "\n" + second;
  }

  private static string TrimTrailingNewLine(string text) => text.TrimEnd('\r', '\n');
}
