namespace TimeWarp.Nuru;

#region Purpose
// Pick the OTLP export URL and protocol for one signal (traces, metrics, logs).
// Generated UseTelemetry() setup calls Configure inside each AddOtlpExporter delegate.
#endregion

#region Design
// The SDK's per-signal AddOtlpExporter builds its options from the base env vars only
// (OTEL_EXPORTER_OTLP_ENDPOINT / _PROTOCOL). It appends /v1/{signal} for http/protobuf only
// when the endpoint came from that env var: setting Endpoint in code turns the append off,
// so a base URL posted to "/" and the collector returned 404 (task 551). It also ignores
// the per-signal OTEL_EXPORTER_OTLP_{SIGNAL}_ENDPOINT / _PROTOCOL vars; only UseOtlpExporter
// reads those.
//
// Configure applies the OTel spec order:
// 1. A code-set NuruTelemetryOptions.OtlpEndpoint wins. It is a base URL, like the env var:
//    for http/protobuf, ForSignal appends v1/{signal} unless the path already ends with it.
// 2. Otherwise OTEL_EXPORTER_OTLP_{SIGNAL}_ENDPOINT is used as-is, per the spec.
// 3. Otherwise Endpoint is left alone, so the SDK's own base-env handling (with the append)
//    stays on.
// A set OTEL_EXPORTER_OTLP_{SIGNAL}_PROTOCOL overrides the protocol for that signal.
// gRPC endpoints pass through unchanged: the SDK always appends the gRPC service path.
#endregion

[EditorBrowsable(EditorBrowsableState.Never)]
public static class NuruOtlpEndpoint
{
  public const string Traces = "traces";

  public const string Metrics = "metrics";

  public const string Logs = "logs";

  public static void Configure(OtlpExporterOptions otlpExporterOptions, string? codeEndpoint, string signal)
  {
    ArgumentNullException.ThrowIfNull(otlpExporterOptions);
    ArgumentException.ThrowIfNullOrEmpty(signal);

    string signalUpper = signal.ToUpperInvariant();

    string? signalProtocol = Environment.GetEnvironmentVariable($"OTEL_EXPORTER_OTLP_{signalUpper}_PROTOCOL");
    if (TryParseProtocol(signalProtocol, out OtlpExportProtocol otlpExportProtocol))
      otlpExporterOptions.Protocol = otlpExportProtocol;

    if (!string.IsNullOrEmpty(codeEndpoint))
    {
      otlpExporterOptions.Endpoint = ForSignal(new Uri(codeEndpoint), otlpExporterOptions.Protocol, signal);
      return;
    }

    string? signalEndpoint = Environment.GetEnvironmentVariable($"OTEL_EXPORTER_OTLP_{signalUpper}_ENDPOINT");
    if (!string.IsNullOrEmpty(signalEndpoint) && Uri.TryCreate(signalEndpoint, UriKind.Absolute, out Uri? signalUri))
      otlpExporterOptions.Endpoint = signalUri;
  }

  public static Uri ForSignal(Uri baseEndpointUri, OtlpExportProtocol otlpExportProtocol, string signal)
  {
    ArgumentNullException.ThrowIfNull(baseEndpointUri);
    ArgumentException.ThrowIfNullOrEmpty(signal);

    if (otlpExportProtocol != OtlpExportProtocol.HttpProtobuf)
      return baseEndpointUri;

    string signalPath = $"/v1/{signal}";
    string trimmed = baseEndpointUri.AbsoluteUri.TrimEnd('/');
    if (trimmed.EndsWith(signalPath, StringComparison.OrdinalIgnoreCase))
      return baseEndpointUri;

    return new Uri(trimmed + signalPath);
  }

  private static bool TryParseProtocol(string? value, out OtlpExportProtocol otlpExportProtocol)
  {
    switch (value?.Trim().ToUpperInvariant())
    {
      case "GRPC":
        otlpExportProtocol = OtlpExportProtocol.Grpc;
        return true;
      case "HTTP/PROTOBUF":
        otlpExportProtocol = OtlpExportProtocol.HttpProtobuf;
        return true;
      default:
        otlpExportProtocol = default;
        return false;
    }
  }
}
