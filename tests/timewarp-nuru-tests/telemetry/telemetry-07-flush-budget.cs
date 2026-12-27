#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 590: FlushTelemetryAsync has no grace delay after a successful export, and a hanging
// export (a blackholed endpoint) costs at most the flush budget: an explicit timeoutMs, or
// OTEL_EXPORTER_OTLP_TIMEOUT when no timeout is passed.
#endregion

#region Design
// Tel07HangingExporter blocks Export on a gate and ignores shutdown, the worst case of a dropped
// endpoint. Each test releases the gate in finally so the export thread ends before the next test.
// Tel07HangingLoggerProvider blocks in Dispose: ILoggerFactory has no timed shutdown, so only the
// outer wait in FlushTelemetryAsync bounds it.
// A flush waits no longer than the exporter timeout instead of a fixed 1000 ms after ForceFlush. The test uses
// 400 ms, well under the 2000 ms default, so the timing tells the two apart.
// A long scheduled delay keeps the span buffered until the flush runs.
// The logger provider is a factory registration so the logger factory's service provider disposes it; an
// instance passed to AddProvider is not disposed.
// The blocking exporter and logger provider release their threads from the test (at most 10 s), and the first
// Dispose comes from the logger factory and hangs until the test's using releases it.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{
  using System.Diagnostics;
  using Microsoft.Extensions.Logging;
  using OpenTelemetry;
  using OpenTelemetry.Trace;

  [TestTag("Telemetry")]
  public class FlushBudgetTests
  {
    internal const string SourceName = "TimeWarp.Nuru.Tests.Tel07";
    internal const string TimeoutVariable = "OTEL_EXPORTER_OTLP_TIMEOUT";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<FlushBudgetTests>();

    public static async Task Should_export_and_return_without_grace_delay_when_export_succeeds()
    {
      using Tel07TimeoutVariable tel07TimeoutVariable = new(null);
      Tel07CountingExporter tel07CountingExporter = new();
      using ActivitySource activitySource = new(SourceName);
      NuruApp nuruApp = new() { TracerProvider = BuildTracerProvider(tel07CountingExporter) };

      using (activitySource.StartActivity("tel07-span"))
      {
      }

      tel07CountingExporter.ExportedCount.ShouldBe(0);

      Stopwatch stopwatch = Stopwatch.StartNew();
      await nuruApp.FlushTelemetryAsync();
      stopwatch.Stop();

      tel07CountingExporter.ExportedCount.ShouldBe(1);
      tel07CountingExporter.ShutdownCalled.ShouldBeTrue();
      nuruApp.TracerProvider.ShouldBeNull();
      stopwatch.ElapsedMilliseconds.ShouldBeLessThan(500);
    }

    public static async Task Should_return_after_timeout_when_export_hangs()
    {
      using Tel07TimeoutVariable tel07TimeoutVariable = new(null);
      using Tel07HangingExporter tel07HangingExporter = new();
      using ActivitySource activitySource = new(SourceName);
      NuruApp nuruApp = new() { TracerProvider = BuildTracerProvider(tel07HangingExporter) };

      using (activitySource.StartActivity("tel07-span"))
      {
      }

      Stopwatch stopwatch = Stopwatch.StartNew();
      await nuruApp.FlushTelemetryAsync(timeoutMs: 300);
      stopwatch.Stop();

      tel07HangingExporter.ExportStarted.ShouldBeTrue();
      nuruApp.TracerProvider.ShouldBeNull();
      stopwatch.ElapsedMilliseconds.ShouldBeGreaterThanOrEqualTo(250);
      stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1500);
    }

    public static async Task Should_use_otlp_timeout_variable_when_no_timeout_is_passed()
    {
      using Tel07TimeoutVariable tel07TimeoutVariable = new("400");
      using Tel07HangingExporter tel07HangingExporter = new();
      using ActivitySource activitySource = new(SourceName);
      NuruApp nuruApp = new() { TracerProvider = BuildTracerProvider(tel07HangingExporter) };

      using (activitySource.StartActivity("tel07-span"))
      {
      }

      Stopwatch stopwatch = Stopwatch.StartNew();
      await nuruApp.FlushTelemetryAsync();
      stopwatch.Stop();

      tel07HangingExporter.ExportStarted.ShouldBeTrue();
      stopwatch.ElapsedMilliseconds.ShouldBeGreaterThanOrEqualTo(350);
      stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1500);
    }

    public static async Task Should_bound_logger_factory_dispose_by_timeout()
    {
      using Tel07HangingLoggerProvider tel07HangingLoggerProvider = new();
      NuruApp nuruApp = new()
      {
        LoggerFactory = LoggerFactory.Create(loggingBuilder => loggingBuilder.Services.AddSingleton<ILoggerProvider>(_ => tel07HangingLoggerProvider))
      };

      Stopwatch stopwatch = Stopwatch.StartNew();
      await nuruApp.FlushTelemetryAsync(timeoutMs: 300);
      stopwatch.Stop();

      nuruApp.LoggerFactory.ShouldBeNull();
      stopwatch.ElapsedMilliseconds.ShouldBeGreaterThanOrEqualTo(250);
      stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1500);
    }

    public static async Task Should_reject_timeout_below_infinite()
    {
      NuruApp nuruApp = new();

      await Should.ThrowAsync<ArgumentOutOfRangeException>(() => nuruApp.FlushTelemetryAsync(timeoutMs: -2));
    }

    private static TracerProvider BuildTracerProvider(BaseExporter<Activity> baseExporter) =>
      Sdk.CreateTracerProviderBuilder()
        .AddSource(SourceName)
        .AddProcessor(new BatchActivityExportProcessor(baseExporter, scheduledDelayMilliseconds: 60_000))
        .Build();
  }

  public sealed class Tel07TimeoutVariable : IDisposable
  {
    private readonly string? Saved;

    public Tel07TimeoutVariable(string? value)
    {
      Saved = Environment.GetEnvironmentVariable(FlushBudgetTests.TimeoutVariable);
      Environment.SetEnvironmentVariable(FlushBudgetTests.TimeoutVariable, value);
    }

    public void Dispose() => Environment.SetEnvironmentVariable(FlushBudgetTests.TimeoutVariable, Saved);
  }
}

public sealed class Tel07CountingExporter : OpenTelemetry.BaseExporter<System.Diagnostics.Activity>
{
  private int Exported;

  public int ExportedCount => Volatile.Read(ref Exported);
  public bool ShutdownCalled { get; private set; }

  public override OpenTelemetry.ExportResult Export(in OpenTelemetry.Batch<System.Diagnostics.Activity> batch)
  {
    Interlocked.Add(ref Exported, (int)batch.Count);
    return OpenTelemetry.ExportResult.Success;
  }

  protected override bool OnShutdown(int timeoutMilliseconds)
  {
    ShutdownCalled = true;
    return true;
  }
}

public sealed class Tel07HangingExporter : OpenTelemetry.BaseExporter<System.Diagnostics.Activity>
{
  private readonly TaskCompletionSource GateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private int Started;

  public bool ExportStarted => Volatile.Read(ref Started) == 1;

  public override OpenTelemetry.ExportResult Export(in OpenTelemetry.Batch<System.Diagnostics.Activity> batch)
  {
    Volatile.Write(ref Started, 1);
    GateTaskCompletionSource.Task.Wait(TimeSpan.FromSeconds(10));
    return OpenTelemetry.ExportResult.Failure;
  }

  protected override void Dispose(bool disposing)
  {
    GateTaskCompletionSource.TrySetResult();
    base.Dispose(disposing);
  }
}

public sealed class Tel07HangingLoggerProvider : Microsoft.Extensions.Logging.ILoggerProvider
{
  private readonly TaskCompletionSource GateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private int DisposeCount;

  public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName) =>
    Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

  public void Dispose()
  {
    if (Interlocked.Increment(ref DisposeCount) == 1)
      GateTaskCompletionSource.Task.Wait(TimeSpan.FromSeconds(10));
    else
      GateTaskCompletionSource.TrySetResult();
  }
}
