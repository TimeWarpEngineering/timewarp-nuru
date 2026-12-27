#region Purpose
// Run one MCP tools/call against a Nuru app: bind with the generated binder, invoke, render the CLI text.
#endregion

#region Design
// Bind failures and handler failures are tool results with isError, not JSON-RPC errors, so an agent sees
// the same message --json-args prints and can correct its arguments. Calls run concurrently: each runs in
// its own NuruCallContext (TimeWarp.Nuru core) with its own TestTerminal, exit code and service scope, and
// with CaptureConsoleOutput its Console.Out/Error writes are routed to that terminal per call; nothing on
// the call path swaps the console or touches Environment.ExitCode. Routes marked [Exclusive] (and every call
// with NuruMcpHostOptions.ExclusiveCalls) take the app's exclusive gate. The MCP SDK cancels the handler's
// token on notifications/cancelled, so only that call stops. RenderAsync supplies the CLI's text and exit
// code; it continues the invoke's context, so the exit code a handler set (NuruCallContext.CurrentExitCode)
// survives and a renderer resolves paths against the call's directory. A non-zero exit code (problem details
// or the handler's) is a tool error.
// A served app (AddServeRoute(), TimeWarp.Nuru.Daemon) attaches NuruApp.RouteForwarder; a call to a route
// that is not local-only goes to that forwarder first, so the MCP host and the CLI share one warm server.
// The server binds the same JSON object with the same public binder and returns the same texts.
// When the app has an IResponseRenderer<SharedProblemDetails>, a bind failure (NuruProblems.FromBindError, Type
// Invalid) and an escaped exception (NuruProblems.FromException, Type Faulted) are rendered with it, so a model
// sees one error format; the server does the same for a forwarded call. A problem renderer that throws
// falls back to plain "Error: ..." text so a tool error never becomes a protocol error. Caller
// cancellation is rethrown, not reported as a tool error. Partial terminal output written before a
// handler exception is kept in the error text.
// Json content format: structuredContent comes from the invoke result and the text RenderAsync wrote,
// never from captured console output, so handler log lines stay in the text content and cannot corrupt
// the structured value. A JSON object result is used as is, any other value is wrapped as
// {"result": value}, a route that returns nothing has none, and a renderer that writes non-JSON text
// for a JSON route also yields none. For a forwarded call the CLR value stayed in the server, so
// numbers and booleans are parsed back from the rendered text by the catalog's return type name.
#endregion

namespace TimeWarp.Nuru.McpHost;

public sealed class NuruMcpToolInvoker
{
  private readonly NuruApp NuruApp;
  private readonly NuruMcpHostOptions NuruMcpHostOptions;

  public NuruMcpToolInvoker(NuruApp nuruApp, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    NuruApp = nuruApp;
    NuruMcpHostOptions = nuruMcpHostOptions?.Clone() ?? new NuruMcpHostOptions();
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
      NuruForwardResult forwardedNuruForwardResult = await nuruRouteForwarder
        .ForwardAsync(NuruApp, NuruForwardRequest.ForInvoke(endpointCapability.Pattern, argumentsJsonDocument.RootElement), cancellationToken)
        .ConfigureAwait(false);
      if (forwardedNuruForwardResult.NuruForwardOutcome != NuruForwardOutcome.RunHere)
        return ForwardedResult(endpointCapability, forwardedNuruForwardResult);
    }

    if (!NuruApp.TryBind(endpointCapability.Pattern, argumentsJsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError))
    {
      return ErrorResult(nuruBindError is null
        ? $"Error: could not bind arguments to '{endpointCapability.Pattern}'."
        : RenderProblemOr(NuruProblems.FromBindError(nuruBindError), nuruBindError.Message));
    }

    using TestTerminal testTerminal = CreateCallTerminal();
    NuruCallContext nuruCallContext = new(testTerminal) { CaptureConsole = NuruMcpHostOptions.CaptureConsoleOutput };
    NuruExclusiveLease nuruExclusiveLease = NuruMcpHostOptions.ExclusiveCalls
      ? await NuruExclusiveLease.EnterAsync(NuruApp, nuruCallContext, cancellationToken).ConfigureAwait(false)
      : NuruExclusiveLease.EmptyNuruExclusiveLease;
    await using (nuruExclusiveLease.ConfigureAwait(false))
    {
      return await InvokeAsync(endpointCapability, nuruBoundRequest, nuruCallContext, testTerminal, cancellationToken).ConfigureAwait(false);
    }
  }

  private static TestTerminal CreateCallTerminal() => new() { SupportsColor = false, IsInteractive = false };

  private async Task<CallToolResult> InvokeAsync(
    EndpointCapability endpointCapability,
    NuruBoundRequest nuruBoundRequest,
    NuruCallContext nuruCallContext,
    TestTerminal testTerminal,
    CancellationToken cancellationToken)
  {
    string stdout;
    string stderr;
    string rendered;
    int exitCode;
    object? result;

    try
    {
      result = await NuruApp.InvokeAsync(nuruBoundRequest, nuruCallContext, cancellationToken).ConfigureAwait(false);

      using TestTerminal renderTestTerminal = CreateCallTerminal();
      exitCode = await NuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal, nuruCallContext).ConfigureAwait(false);

      rendered = renderTestTerminal.Output;
      stdout = testTerminal.Output + rendered;
      stderr = testTerminal.ErrorOutput + renderTestTerminal.ErrorOutput;
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
#pragma warning disable CA1031 // A handler failure is reported to the agent as a tool error, like the CLI's stderr.
    catch (Exception exception)
#pragma warning restore CA1031
    {
      string partial = JoinNonEmpty(testTerminal.Output, testTerminal.ErrorOutput);
      return ErrorResult(JoinNonEmpty(partial, RenderProblemOr(NuruProblems.FromException(exception), $"Error: {exception.Message}")));
    }

    if (exitCode != 0)
    {
      string message = JoinNonEmpty(stderr, stdout);
      return ErrorResult(message.Length > 0 ? message : $"Error: '{endpointCapability.Pattern}' exited with code {exitCode.ToString(CultureInfo.InvariantCulture)}.");
    }

    CallToolResult successCallToolResult = new() { Content = [], IsError = false };

    string text = TrimTrailingNewLine(stdout);
    if (text.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = text });

    string diagnostics = TrimTrailingNewLine(stderr);
    if (diagnostics.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = diagnostics });

    if (NuruMcpHostOptions.NuruMcpContentFormat == NuruMcpContentFormat.Json)
      successCallToolResult.StructuredContent = CreateStructuredContent(endpointCapability, result, TrimTrailingNewLine(rendered));

    return successCallToolResult;
  }

  private CallToolResult ForwardedResult(EndpointCapability endpointCapability, NuruForwardResult forwardedNuruForwardResult)
  {
    string stdout = forwardedNuruForwardResult.Output + forwardedNuruForwardResult.RenderedOutput;
    if (forwardedNuruForwardResult.ExitCode != 0)
    {
      string message = JoinNonEmpty(forwardedNuruForwardResult.ErrorOutput, stdout);
      return ErrorResult(message.Length > 0 ? message : $"Error: '{endpointCapability.Pattern}' exited with code {forwardedNuruForwardResult.ExitCode.ToString(CultureInfo.InvariantCulture)}.");
    }

    CallToolResult successCallToolResult = new() { Content = [], IsError = false };

    string text = TrimTrailingNewLine(stdout);
    if (text.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = text });

    string diagnostics = TrimTrailingNewLine(forwardedNuruForwardResult.ErrorOutput);
    if (diagnostics.Length > 0)
      successCallToolResult.Content.Add(new TextContentBlock { Text = diagnostics });

    if (NuruMcpHostOptions.NuruMcpContentFormat == NuruMcpContentFormat.Json)
    {
      string rendered = TrimTrailingNewLine(forwardedNuruForwardResult.RenderedOutput);
      successCallToolResult.StructuredContent = CreateStructuredContent(endpointCapability, ParseRenderedScalar(endpointCapability, rendered), rendered);
    }

    return successCallToolResult;
  }

  private static object? ParseRenderedScalar(EndpointCapability endpointCapability, string text)
  {
    if (text.Length == 0)
      return null;

    string typeName = (endpointCapability.ReturnType?.Name ?? "").TrimEnd('?');
    if (typeName.StartsWith("System.", StringComparison.Ordinal))
      typeName = typeName["System.".Length..];
    return typeName switch
    {
      "bool" or "Boolean" when bool.TryParse(text, out bool value) => value,
      "byte" or "sbyte" or "short" or "ushort" or "int" or "uint" or "long"
        or "Byte" or "SByte" or "Int16" or "UInt16" or "Int32" or "UInt32" or "Int64"
        when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) => value,
      "ulong" or "UInt64" when ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong value) => value,
      "float" or "double" or "Single" or "Double"
        when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) => value,
      "decimal" or "Decimal" when decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) => value,
      "string" or "String" => text,
      _ => null
    };
  }

  private static JsonElement? CreateStructuredContent(EndpointCapability endpointCapability, object? result, string text)
  {
    ReturnTypeKind? returnTypeKind = endpointCapability.ReturnType?.Kind;
    if (returnTypeKind == ReturnTypeKind.Unit || (result is null && text.Length == 0))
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

    return Wrap(utf8JsonWriter => WriteScalar(utf8JsonWriter, result, text));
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

  private static void WriteScalar(Utf8JsonWriter utf8JsonWriter, object? result, string text)
  {
    switch (result)
    {
      case bool value: utf8JsonWriter.WriteBooleanValue(value); break;
      case byte value: utf8JsonWriter.WriteNumberValue(value); break;
      case sbyte value: utf8JsonWriter.WriteNumberValue(value); break;
      case short value: utf8JsonWriter.WriteNumberValue(value); break;
      case ushort value: utf8JsonWriter.WriteNumberValue(value); break;
      case int value: utf8JsonWriter.WriteNumberValue(value); break;
      case uint value: utf8JsonWriter.WriteNumberValue(value); break;
      case long value: utf8JsonWriter.WriteNumberValue(value); break;
      case ulong value: utf8JsonWriter.WriteNumberValue(value); break;
      case float value when float.IsFinite(value): utf8JsonWriter.WriteNumberValue(value); break;
      case double value when double.IsFinite(value): utf8JsonWriter.WriteNumberValue(value); break;
      case decimal value: utf8JsonWriter.WriteNumberValue(value); break;
      case string value: utf8JsonWriter.WriteStringValue(value); break;
      default: utf8JsonWriter.WriteStringValue(text); break;
    }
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

  private string RenderProblemOr(SharedProblemDetails sharedProblemDetails, string fallback)
  {
    try
    {
      return NuruApp.TryRenderProblem(sharedProblemDetails, out string? text) ? text : fallback;
    }
#pragma warning disable CA1031 // A failing renderer must not turn a tool error into a protocol error.
    catch (Exception)
#pragma warning restore CA1031
    {
      return fallback;
    }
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
