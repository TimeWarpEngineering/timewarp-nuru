#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 561: UseTelemetry(o => o.ActivitySources.Add(..) / o.Meters.Add(..)) exports spans and
// metrics a library puts on its own source, such as TimeWarp.Taratibu walk spans. Runs an app
// against an in-process OTLP/HTTP collector and looks for the span and instrument names in the
// exported payloads. Without the option the same span is not exported.
#endregion

#region Design
// The command span from TelemetryBehavior still exports; the library span does not unless its source is added.
// OTLP protobuf stores span, scope and instrument names as plain UTF-8, so a Latin-1 view of the body is
// enough to look for them without a protobuf decoder.
// The listener loop ends with an exception when the listener closes; that is expected.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{
  using System.Collections.Concurrent;
  using System.Diagnostics;
  using System.Diagnostics.Metrics;
  using System.Net;
  using System.Net.Sockets;
  using System.Text;

  [TestTag("Telemetry")]
  public class ExtraActivitySourceTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ExtraActivitySourceTests>();

    public static async Task Should_export_spans_and_metrics_from_configured_sources()
    {
      using Tel06Environment tel06Environment = new();
      using Tel06OtlpCollector tel06OtlpCollector = new();
      Tel06Environment.PointAt(tel06OtlpCollector.Prefix);

      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry(nuruTelemetryOptions =>
        {
          nuruTelemetryOptions.EnableLogging = false;
          nuruTelemetryOptions.ActivitySources.Add(Tel06Library.SourceName);
          nuruTelemetryOptions.Meters.Add(Tel06Library.MeterName);
        })
        .Map("tel06-walk")
          .WithHandler(Tel06Library.Walk)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel06-walk"]);

      exitCode.ShouldBe(0);
      string traces = await tel06OtlpCollector.WaitForBodyAsync("/v1/traces", Tel06Library.SpanName);
      traces.ShouldContain(Tel06Library.SpanName);
      traces.ShouldContain(Tel06Library.SourceName);
      string metrics = await tel06OtlpCollector.WaitForBodyAsync("/v1/metrics", Tel06Library.CounterName);
      metrics.ShouldContain(Tel06Library.CounterName);
    }

    public static async Task Should_not_export_library_span_without_option()
    {
      using Tel06Environment tel06Environment = new();
      using Tel06OtlpCollector tel06OtlpCollector = new();
      Tel06Environment.PointAt(tel06OtlpCollector.Prefix);

      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry(nuruTelemetryOptions => nuruTelemetryOptions.EnableLogging = false)
        .Map("tel06-plain")
          .WithHandler(Tel06Library.Walk)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel06-plain"]);

      exitCode.ShouldBe(0);
      string traces = await tel06OtlpCollector.WaitForBodyAsync("/v1/traces", "tel06-plain");
      traces.ShouldContain("tel06-plain");
      traces.Contains(Tel06Library.SpanName, StringComparison.Ordinal).ShouldBeFalse();
    }
  }

  public static class Tel06Library
  {
    public const string SourceName = "TimeWarp.Nuru.Tests.Tel06Library";
    public const string MeterName = "TimeWarp.Nuru.Tests.Tel06Library.Meter";
    public const string SpanName = "tel06-library-walk-node";
    public const string CounterName = "tel06_library_walk_nodes";

    private static readonly ActivitySource ActivitySource = new(SourceName);
    private static readonly Meter LibraryMeter = new(MeterName);
    private static readonly Counter<long> WalkNodesCounter = LibraryMeter.CreateCounter<long>(CounterName);

    public static string Walk()
    {
      using Activity? activity = ActivitySource.StartActivity(SpanName);
      WalkNodesCounter.Add(1);
      return "walked";
    }
  }

  public sealed class Tel06Environment : IDisposable
  {
    private static readonly string[] Names =
    [
      "OTEL_EXPORTER_OTLP_ENDPOINT",
      "OTEL_EXPORTER_OTLP_PROTOCOL",
      "OTEL_EXPORTER_OTLP_TRACES_ENDPOINT",
      "OTEL_EXPORTER_OTLP_TRACES_PROTOCOL",
      "OTEL_EXPORTER_OTLP_METRICS_ENDPOINT",
      "OTEL_EXPORTER_OTLP_METRICS_PROTOCOL",
      "OTEL_EXPORTER_OTLP_LOGS_ENDPOINT",
      "OTEL_EXPORTER_OTLP_LOGS_PROTOCOL",
    ];

    private readonly Dictionary<string, string?> Saved = [];

    public Tel06Environment()
    {
      foreach (string name in Names)
      {
        Saved[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, null);
      }
    }

    public static void PointAt(string endpoint)
    {
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint);
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
    }

    public void Dispose()
    {
      foreach (KeyValuePair<string, string?> entryKeyValuePair in Saved)
      {
        Environment.SetEnvironmentVariable(entryKeyValuePair.Key, entryKeyValuePair.Value);
      }
    }
  }

  public sealed class Tel06OtlpCollector : IDisposable
  {
    private readonly HttpListener HttpListener = new();
    private readonly ConcurrentQueue<(string Path, string Body)> RequestsConcurrentQueue = new();
    private readonly Task Loop;

    public Tel06OtlpCollector()
    {
      int port = FreePort();
      Prefix = $"http://127.0.0.1:{port}/";
      HttpListener.Prefixes.Add(Prefix);
      HttpListener.Start();
      Loop = Task.Run(ServeAsync);
    }

    public string Prefix { get; }

    public async Task<string> WaitForBodyAsync(string path, string marker)
    {
      for (int attempt = 0; attempt < 200 && !Bodies(path).Contains(marker, StringComparison.Ordinal); attempt++)
      {
        await Task.Delay(50);
      }

      return Bodies(path);
    }

    public void Dispose()
    {
      HttpListener.Close();
      try
      {
        Loop.Wait(TimeSpan.FromSeconds(5));
      }
      catch (AggregateException)
      {
      }
    }

    private string Bodies(string path) =>
      string.Join("\n", RequestsConcurrentQueue.Where(r => r.Path == path).Select(static r => r.Body));

    private async Task ServeAsync()
    {
      while (HttpListener.IsListening)
      {
        HttpListenerContext httpListenerContext;
        try
        {
          httpListenerContext = await HttpListener.GetContextAsync();
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
          return;
        }

        using MemoryStream bodyMemoryStream = new();
        await httpListenerContext.Request.InputStream.CopyToAsync(bodyMemoryStream);
        RequestsConcurrentQueue.Enqueue((httpListenerContext.Request.Url!.AbsolutePath, Encoding.Latin1.GetString(bodyMemoryStream.ToArray())));
        httpListenerContext.Response.StatusCode = 200;
        httpListenerContext.Response.Close();
      }
    }

    private static int FreePort()
    {
      using TcpListener probeTcpListener = new(IPAddress.Loopback, 0);
      probeTcpListener.Start();
      int port = ((IPEndPoint)probeTcpListener.LocalEndpoint).Port;
      probeTcpListener.Stop();
      return port;
    }
  }
}
