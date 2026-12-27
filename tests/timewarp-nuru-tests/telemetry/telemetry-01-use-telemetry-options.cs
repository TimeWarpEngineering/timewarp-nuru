#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 470-001: UseTelemetry(Action<NuruTelemetryOptions>) applies Enable* flags and OtlpEndpoint.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{

[TestTag("Telemetry")]
public class UseTelemetryOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UseTelemetryOptionsTests>();

  public static async Task Should_apply_otlp_endpoint_and_enable_flags()
  {
    using TestTerminal testTerminal = new();
    Tel01Capture.Reset();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseTelemetry(nuruTelemetryOptions =>
      {
        nuruTelemetryOptions.OtlpEndpoint = "http://127.0.0.1:9";
        nuruTelemetryOptions.EnableTracing = true;
        nuruTelemetryOptions.EnableMetrics = false;
        nuruTelemetryOptions.EnableLogging = false;
        nuruTelemetryOptions.ServiceName = "tel01-cli";
      })
      .Map("tel01-probe")
        .WithHandler(Tel01Capture.Probe)
        .AsQuery()
        .Done()
      .Build();

    Tel01Capture.NuruApp = nuruApp;
    int exitCode = await nuruApp.RunAsync(["tel01-probe"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("ok").ShouldBeTrue();
    Tel01Capture.TracerWasSet.ShouldBe(true);
    Tel01Capture.MeterWasSet.ShouldBe(false);
  }
}

}

public static class Tel01Capture
{
  public static NuruApp? NuruApp { get; set; }
  public static bool? TracerWasSet { get; set; }
  public static bool? MeterWasSet { get; set; }

  public static void Reset()
  {
    NuruApp = null;
    TracerWasSet = null;
    MeterWasSet = null;
  }

  public static string Probe()
  {
    TracerWasSet = NuruApp?.TracerProvider is not null;
    MeterWasSet = NuruApp?.MeterProvider is not null;
    return "ok";
  }
}
