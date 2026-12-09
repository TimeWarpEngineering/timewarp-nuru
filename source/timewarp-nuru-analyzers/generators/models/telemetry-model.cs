namespace TimeWarp.Nuru.Generators;

#region Purpose
// Compile-time snapshot of NuruTelemetryOptions extracted from UseTelemetry(Action<>).
#endregion

#region Design
// Null ServiceName / ServiceVersion / OtlpEndpoint mean "use the generated fallback"
// (assembly name, assembly version, OTEL_EXPORTER_OTLP_ENDPOINT). Enable* flags default
// true to match NuruTelemetryOptions. The generator emits property-then-env for the
// OTLP endpoint and env-then-property for service name, matching the runtime type.
// ActivitySources / Meters are the extra names an app adds. They are compile-time
// constant strings carried into AddSource / AddMeter literals; empty means Nuru's sources only.
// EquatableArray keeps record equality structural for generator caching.
#endregion

public sealed record TelemetryModel(
  string? ServiceName,
  string? ServiceVersion,
  bool EnableTracing,
  bool EnableMetrics,
  bool EnableLogging,
  string? OtlpEndpoint,
  EquatableArray<string> ActivitySourcesEquatableArray,
  EquatableArray<string> MetersEquatableArray)
{
  public static readonly TelemetryModel DefaultTelemetryModel = new(
    ServiceName: null,
    ServiceVersion: null,
    EnableTracing: true,
    EnableMetrics: true,
    EnableLogging: true,
    OtlpEndpoint: null,
    ActivitySourcesEquatableArray: [],
    MetersEquatableArray: []);
}
