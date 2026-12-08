// Probe (nuru#242): UseTelemetry options reach the exporter. UseTelemetry() on its own registers
// TelemetryBehavior and so makes one span per command (telemetry.md, "What UseTelemetry() emits").
// The probe does not add the behavior itself: an explicit AddBehavior(typeof(TelemetryBehavior))
// hid nuru#552, where UseTelemetry() alone exported no command spans. Metrics and logs are off, so
// the listener receives bytes only when a command span is exported. The check listens on the
// literal endpoint below; the generator reads these options at compile time, so they must be
// literals. The http/protobuf case (OTEL_EXPORTER_OTLP_PROTOCOL in cases.tsv) checks the request
// path: nuru#551 posted to the base endpoint instead of /v1/traces.
// (why: task 613 2026-12-09, 551 and 552 shipped past this probe)
using TimeWarp.Nuru;

NuruApp app = NuruApp.CreateBuilder()
  .UseTelemetry(options =>
  {
    options.ServiceName = "nuru-probe-telemetry";
    options.OtlpEndpoint = "http://127.0.0.1:43177";
    options.EnableTracing = true;
    options.EnableMetrics = false;
    options.EnableLogging = false;
  })
  .Map("ping")
    .WithHandler(() => "pong")
    .AsQuery()
    .Done()
  .Build();

return await app.RunAsync(args);
