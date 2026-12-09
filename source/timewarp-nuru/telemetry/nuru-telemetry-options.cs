#region Purpose
// Options class configuring Nuru's OpenTelemetry integration: service identity, OTLP endpoint, and related
// settings.
#endregion

#region Design
// NuruTelemetryOptions is a compile-time contract: TelemetryOptionsExtractor reads the UseTelemetry
// lambda at build time and emits the OTLP setup from it, so each value must be a literal or a
// const. It reads ServiceName, ServiceVersion, EnableTracing, EnableMetrics, EnableLogging,
// OtlpEndpoint, and ActivitySources.Add / Meters.Add. A value it cannot read reports NURU_T001,
// and a fallback applies per member: OtlpEndpoint uses OTEL_EXPORTER_OTLP_ENDPOINT; ServiceName
// and ServiceVersion use OTEL_SERVICE_NAME / OTEL_SERVICE_VERSION and then the entry assembly;
// the Enable* flags keep their default (true); a non-constant ActivitySources / Meters name is
// not added. Export is off unless an endpoint is known, so a CLI sends nothing by default and
// deployment opts in through the OTEL_* environment variables.
// ServiceName and ServiceVersion default to the entry assembly (ServiceName falls back to "nuru-app") and
// OTEL_SERVICE_NAME / OTEL_SERVICE_VERSION override them. OtlpEndpoint is a base URL with the same meaning
// as OTEL_EXPORTER_OTLP_ENDPOINT and takes precedence over every OTEL_EXPORTER_OTLP_*_ENDPOINT variable;
// see NuruOtlpEndpoint for the path rules. ActivitySources and Meters add to Nuru's own TimeWarp.Nuru and
// TimeWarp.Nuru.Behavior names, and OpenTelemetry wildcards pass through unchanged. OTLP sinks receive
// process telemetry and are a trust boundary: point this only at collectors you control or trust.
#endregion

namespace TimeWarp.Nuru;

public sealed class NuruTelemetryOptions
{
  public string ServiceName { get; set; } = GetDefaultServiceName();

  public string? ServiceVersion { get; set; } = GetDefaultServiceVersion();

  public bool EnableTracing { get; set; } = true;

  public bool EnableMetrics { get; set; } = true;

  public bool EnableLogging { get; set; } = true;

  public string? OtlpEndpoint { get; set; }

  public IList<string> ActivitySources { get; } = [];

  public IList<string> Meters { get; } = [];

  internal string? EffectiveOtlpEndpoint =>
    OtlpEndpoint ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

  internal string EffectiveServiceName =>
    Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME") ?? ServiceName;

  internal bool ShouldExportTelemetry => !string.IsNullOrEmpty(EffectiveOtlpEndpoint);

  private static string GetDefaultServiceName()
  {
    return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "nuru-app";
  }

  private static string? GetDefaultServiceVersion()
  {
    return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString();
  }
}
