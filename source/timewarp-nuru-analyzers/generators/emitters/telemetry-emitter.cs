#region Purpose
// Emits OpenTelemetry setup (ActivitySource, Meter, TracerProvider, MeterProvider) when UseTelemetry() is called.
#endregion

#region Design
// When telemetry is enabled, this emitter generates:
// - ActivitySource and Meter static fields
// - TracerProvider and MeterProvider setup code
//
// Command spans and command metrics are not emitted here. UseTelemetry() registers
// TelemetryBehavior as the app's outermost behavior (IrAppBuilder.EffectiveBehaviors),
// and the setup below listens to its "TimeWarp.Nuru.Behavior" source and meter.
//
// Extra sources and meters an app names through NuruTelemetryOptions.ActivitySources / Meters
// (for example "TimeWarp.Taratibu" walk spans) are added after Nuru's own, one literal
// AddSource / AddMeter call per name. With none configured the output is unchanged.
// - Extension methods are emitted in static form with `global::` declaring types because the generated file
//   cannot rely on the app's usings.
// - Exporters never get `o.Endpoint = <base>` directly, which would turn off the SDK's `/v1/{signal}` append
//   for http/protobuf; `NuruOtlpEndpoint.Configure` sets the per-signal URL instead.
// - Logging minimum level is set by configuring `LoggerFilterOptions.MinLevel` directly, because
//   `SetMinimumLevel` in static form is ambiguous (CS0433).
// - Telemetry is flushed before RunAsync returns; CLI apps exit right after the run.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class TelemetryEmitter
{
  public static void EmitTelemetryFields(StringBuilder stringBuilder, bool enableTracing, bool enableMetrics)
  {
    if (!enableTracing && !enableMetrics)
      return;

    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // TELEMETRY INFRASTRUCTURE (generated because UseTelemetry() was called)");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();
    if (enableTracing)
    {
      stringBuilder.AppendLine("  private static readonly global::System.Diagnostics.ActivitySource __activitySource = new(\"TimeWarp.Nuru\", \"1.0.0\");");
    }

    if (enableMetrics)
    {
      stringBuilder.AppendLine("  private static readonly global::System.Diagnostics.Metrics.Meter __meter = new(\"TimeWarp.Nuru\", \"1.0.0\");");
    }

    stringBuilder.AppendLine();
  }

  public static void EmitTelemetrySetup(StringBuilder stringBuilder, TelemetryModel optionsTelemetryModel)
  {
    if (!optionsTelemetryModel.EnableTracing && !optionsTelemetryModel.EnableMetrics && !optionsTelemetryModel.EnableLogging)
    {
      return;
    }

    stringBuilder.AppendLine("    // Setup telemetry providers if an OTLP endpoint is configured");
    if (!string.IsNullOrEmpty(optionsTelemetryModel.OtlpEndpoint))
    {
      stringBuilder.AppendLine($"    string? __otlpEndpoint = \"{EmitterStringUtils.EscapeForStringLiteral(optionsTelemetryModel.OtlpEndpoint)}\";");
    }
    else
    {
      stringBuilder.AppendLine("    string? __otlpEndpoint = global::System.Environment.GetEnvironmentVariable(\"OTEL_EXPORTER_OTLP_ENDPOINT\");");
    }

    stringBuilder.AppendLine("    if (!string.IsNullOrEmpty(__otlpEndpoint))");
    stringBuilder.AppendLine("    {");

    if (!string.IsNullOrEmpty(optionsTelemetryModel.ServiceName))
    {
      stringBuilder.AppendLine("      string __serviceName = global::System.Environment.GetEnvironmentVariable(\"OTEL_SERVICE_NAME\")");
      stringBuilder.AppendLine($"        ?? \"{EmitterStringUtils.EscapeForStringLiteral(optionsTelemetryModel.ServiceName)}\";");
    }
    else
    {
      stringBuilder.AppendLine("      string __serviceName = global::System.Environment.GetEnvironmentVariable(\"OTEL_SERVICE_NAME\")");
      stringBuilder.AppendLine("        ?? global::System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name");
      stringBuilder.AppendLine("        ?? \"nuru-app\";");
    }

    if (!string.IsNullOrEmpty(optionsTelemetryModel.ServiceVersion))
    {
      stringBuilder.AppendLine("      string? __serviceVersion = global::System.Environment.GetEnvironmentVariable(\"OTEL_SERVICE_VERSION\")");
      stringBuilder.AppendLine($"        ?? \"{EmitterStringUtils.EscapeForStringLiteral(optionsTelemetryModel.ServiceVersion)}\";");
    }
    else
    {
      stringBuilder.AppendLine("      string? __serviceVersion = global::System.Environment.GetEnvironmentVariable(\"OTEL_SERVICE_VERSION\")");
      stringBuilder.AppendLine("        ?? global::System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString();");
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      global::OpenTelemetry.Resources.ResourceBuilder __resource = global::OpenTelemetry.Resources.ResourceBuilderExtensions.AddService(");
    stringBuilder.AppendLine("        global::OpenTelemetry.Resources.ResourceBuilder.CreateDefault(), serviceName: __serviceName, serviceVersion: __serviceVersion);");
    stringBuilder.AppendLine();
    if (!string.IsNullOrEmpty(optionsTelemetryModel.OtlpEndpoint))
    {
      stringBuilder.AppendLine("      string? __otlpCodeEndpoint = __otlpEndpoint;");
    }
    else
    {
      stringBuilder.AppendLine("      string? __otlpCodeEndpoint = null;");
    }

    stringBuilder.AppendLine();

    if (optionsTelemetryModel.EnableTracing)
    {
      stringBuilder.AppendLine("      global::OpenTelemetry.Trace.TracerProviderBuilder __tracerBuilder = global::OpenTelemetry.Sdk.CreateTracerProviderBuilder();");
      stringBuilder.AppendLine("      __tracerBuilder = global::OpenTelemetry.Trace.TracerProviderBuilderExtensions.SetResourceBuilder(__tracerBuilder, __resource);");
      stringBuilder.AppendLine("      __tracerBuilder = __tracerBuilder.AddSource(__activitySource.Name);");
      stringBuilder.AppendLine("      __tracerBuilder = __tracerBuilder.AddSource(\"TimeWarp.Nuru.Behavior\"); // Command spans (TelemetryBehavior)");
      foreach (string source in optionsTelemetryModel.ActivitySourcesEquatableArray)
      {
        stringBuilder.AppendLine($"      __tracerBuilder = __tracerBuilder.AddSource(\"{EmitterStringUtils.EscapeForStringLiteral(source)}\");");
      }

      stringBuilder.AppendLine($"      __tracerBuilder = global::OpenTelemetry.Trace.OtlpTraceExporterHelperExtensions.AddOtlpExporter(__tracerBuilder, {ConfigureExporter("Traces")});");
      stringBuilder.AppendLine("      app.TracerProvider = global::OpenTelemetry.Trace.TracerProviderBuilderExtensions.Build(__tracerBuilder);");
      stringBuilder.AppendLine();
    }

    if (optionsTelemetryModel.EnableMetrics)
    {
      stringBuilder.AppendLine("      global::OpenTelemetry.Metrics.MeterProviderBuilder __meterBuilder = global::OpenTelemetry.Sdk.CreateMeterProviderBuilder();");
      stringBuilder.AppendLine("      __meterBuilder = global::OpenTelemetry.Metrics.MeterProviderBuilderExtensions.SetResourceBuilder(__meterBuilder, __resource);");
      stringBuilder.AppendLine("      __meterBuilder = __meterBuilder.AddMeter(__meter.Name);");
      stringBuilder.AppendLine("      __meterBuilder = __meterBuilder.AddMeter(\"TimeWarp.Nuru.Behavior\"); // Command metrics (TelemetryBehavior)");
      foreach (string meter in optionsTelemetryModel.MetersEquatableArray)
      {
        stringBuilder.AppendLine($"      __meterBuilder = __meterBuilder.AddMeter(\"{EmitterStringUtils.EscapeForStringLiteral(meter)}\");");
      }

      stringBuilder.AppendLine($"      __meterBuilder = global::OpenTelemetry.Metrics.OtlpMetricExporterExtensions.AddOtlpExporter(__meterBuilder, {ConfigureExporter("Metrics")});");
      stringBuilder.AppendLine("      app.MeterProvider = global::OpenTelemetry.Metrics.MeterProviderBuilderExtensions.Build(__meterBuilder);");
      stringBuilder.AppendLine();
    }

    if (optionsTelemetryModel.EnableLogging)
    {
      stringBuilder.AppendLine("      // Logging: Export structured logs to OTLP");
      stringBuilder.AppendLine("      app.LoggerFactory = global::Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine("        global::Microsoft.Extensions.DependencyInjection.OptionsServiceCollectionExtensions.Configure<global::Microsoft.Extensions.Logging.LoggerFilterOptions>(");
      stringBuilder.AppendLine("          builder.Services, o => o.MinLevel = global::Microsoft.Extensions.Logging.LogLevel.Information);");
      stringBuilder.AppendLine("        global::Microsoft.Extensions.Logging.OpenTelemetryLoggingExtensions.AddOpenTelemetry(builder, options =>");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine("          options.SetResourceBuilder(__resource);");
      stringBuilder.AppendLine($"          global::OpenTelemetry.Logs.OtlpLogExporterHelperExtensions.AddOtlpExporter(options, {ConfigureExporter("Logs")});");
      stringBuilder.AppendLine("        });");
      stringBuilder.AppendLine("      });");
    }

    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }

  private static string ConfigureExporter(string signalConstant) =>
    "o => global::TimeWarp.Nuru.NuruOtlpEndpoint.Configure(o, __otlpCodeEndpoint, "
    + $"global::TimeWarp.Nuru.NuruOtlpEndpoint.{signalConstant})";

  public static void EmitTelemetryFlush(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("    // Flush telemetry before exit (critical for CLI apps)");
    stringBuilder.AppendLine("    await app.FlushTelemetryAsync().ConfigureAwait(false);");
  }
}
