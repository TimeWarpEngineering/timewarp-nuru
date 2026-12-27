#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 551: OTLP http/protobuf export posts each signal to {base}/v1/{signal}. Before the fix
// the generated setup set o.Endpoint = <base> on every exporter, which turns off the SDK's
// signal-path append, so every export posted to "/" and the collector returned 404.
// Covers NuruOtlpEndpoint resolution (http/protobuf and grpc, code and env endpoints) and an
// end-to-end run against a local HTTP sink that records the request paths.
// Kanban 552: the probe starts no span of its own, so /v1/traces proves UseTelemetry() alone
// exports a command span.
#endregion

#region Design
// Traces has no per-signal variables, so the SDK's base-env values stay untouched.
// The listener loop ends with an exception when the listener closes; that is expected.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{
  using System.Collections.Concurrent;
  using System.Net;
  using System.Net.Sockets;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Logging;
  using OpenTelemetry.Exporter;

  [TestTag("Telemetry")]
  public class OtlpEndpointPathTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<OtlpEndpointPathTests>();

    public static async Task Should_append_signal_path_for_http_protobuf()
    {
      NuruOtlpEndpoint.ForSignal(new Uri("http://collector:4318"), OtlpExportProtocol.HttpProtobuf, NuruOtlpEndpoint.Traces)
        .AbsoluteUri.ShouldBe("http://collector:4318/v1/traces");
      NuruOtlpEndpoint.ForSignal(new Uri("https://otlp.timewarp.work/"), OtlpExportProtocol.HttpProtobuf, NuruOtlpEndpoint.Metrics)
        .AbsoluteUri.ShouldBe("https://otlp.timewarp.work/v1/metrics");
      NuruOtlpEndpoint.ForSignal(new Uri("http://collector:4318/otlp/"), OtlpExportProtocol.HttpProtobuf, NuruOtlpEndpoint.Logs)
        .AbsoluteUri.ShouldBe("http://collector:4318/otlp/v1/logs");

      await Task.CompletedTask;
    }

    public static async Task Should_keep_http_endpoint_that_already_ends_with_signal_path()
    {
      NuruOtlpEndpoint.ForSignal(new Uri("http://collector:4318/v1/traces"), OtlpExportProtocol.HttpProtobuf, NuruOtlpEndpoint.Traces)
        .AbsoluteUri.ShouldBe("http://collector:4318/v1/traces");
      NuruOtlpEndpoint.ForSignal(new Uri("http://collector:4318/v1/logs/"), OtlpExportProtocol.HttpProtobuf, NuruOtlpEndpoint.Logs)
        .AbsoluteUri.ShouldBe("http://collector:4318/v1/logs/");

      await Task.CompletedTask;
    }

    public static async Task Should_leave_grpc_endpoint_unchanged()
    {
      Uri endpointUri = new("http://collector:4317");
      NuruOtlpEndpoint.ForSignal(endpointUri, OtlpExportProtocol.Grpc, NuruOtlpEndpoint.Traces).ShouldBe(endpointUri);
      NuruOtlpEndpoint.ForSignal(endpointUri, OtlpExportProtocol.Grpc, NuruOtlpEndpoint.Metrics).ShouldBe(endpointUri);
      NuruOtlpEndpoint.ForSignal(endpointUri, OtlpExportProtocol.Grpc, NuruOtlpEndpoint.Logs).ShouldBe(endpointUri);

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_code_endpoint_as_base_url()
    {
      using Tel04Environment tel04Environment = new();

      OtlpExporterOptions httpOtlpExporterOptions = new() { Protocol = OtlpExportProtocol.HttpProtobuf };
      NuruOtlpEndpoint.Configure(httpOtlpExporterOptions, "https://otlp.timewarp.work/", NuruOtlpEndpoint.Metrics);
      httpOtlpExporterOptions.Endpoint.AbsoluteUri.ShouldBe("https://otlp.timewarp.work/v1/metrics");

      OtlpExporterOptions grpcOtlpExporterOptions = new() { Protocol = OtlpExportProtocol.Grpc };
      NuruOtlpEndpoint.Configure(grpcOtlpExporterOptions, "http://collector:4317", NuruOtlpEndpoint.Metrics);
      grpcOtlpExporterOptions.Endpoint.AbsoluteUri.ShouldBe("http://collector:4317/");

      await Task.CompletedTask;
    }

    public static async Task Should_prefer_code_endpoint_over_signal_env_endpoint()
    {
      using Tel04Environment tel04Environment = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_TRACES_ENDPOINT", "http://env-collector:4318/custom/traces");

      OtlpExporterOptions otlpExporterOptions = new() { Protocol = OtlpExportProtocol.HttpProtobuf };
      NuruOtlpEndpoint.Configure(otlpExporterOptions, "http://code-collector:4318", NuruOtlpEndpoint.Traces);

      otlpExporterOptions.Endpoint.AbsoluteUri.ShouldBe("http://code-collector:4318/v1/traces");

      await Task.CompletedTask;
    }

    public static async Task Should_apply_signal_env_endpoint_and_protocol_as_is()
    {
      using Tel04Environment tel04Environment = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", "http://base:4317");
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "grpc");
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_LOGS_ENDPOINT", "http://logs:4318/custom/logs");
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_LOGS_PROTOCOL", "http/protobuf");

      OtlpExporterOptions logsOtlpExporterOptions = new();
      NuruOtlpEndpoint.Configure(logsOtlpExporterOptions, codeEndpoint: null, NuruOtlpEndpoint.Logs);
      logsOtlpExporterOptions.Endpoint.AbsoluteUri.ShouldBe("http://logs:4318/custom/logs");
      logsOtlpExporterOptions.Protocol.ShouldBe(OtlpExportProtocol.HttpProtobuf);

      OtlpExporterOptions tracesOtlpExporterOptions = new();
      NuruOtlpEndpoint.Configure(tracesOtlpExporterOptions, codeEndpoint: null, NuruOtlpEndpoint.Traces);
      tracesOtlpExporterOptions.Endpoint.AbsoluteUri.ShouldBe("http://base:4317/");
      tracesOtlpExporterOptions.Protocol.ShouldBe(OtlpExportProtocol.Grpc);

      await Task.CompletedTask;
    }

    public static async Task Should_export_http_signals_to_v1_paths_for_base_env_endpoint()
    {
      using Tel04Environment tel04Environment = new();
      using Tel04OtlpSink tel04OtlpSink = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", tel04OtlpSink.Prefix);
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

      await Tel04Capture.RunProbeAsync();

      string[] paths = await tel04OtlpSink.WaitForPathsAsync("/v1/traces", "/v1/metrics", "/v1/logs");
      paths.ShouldContain("/v1/traces");
      paths.ShouldContain("/v1/metrics");
      paths.ShouldContain("/v1/logs");
      paths.ShouldNotContain("/");
    }

    public static async Task Should_export_cached_and_new_service_logs_on_the_second_run()
    {
      using Tel04Environment tel04Environment = new();
      using Tel04OtlpSink firstTel04OtlpSink = new();
      using Tel04OtlpSink secondTel04OtlpSink = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
      using TestTerminal testTerminal = new();
      await using NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<ITel04Early, Tel04Early>();
          serviceCollection.AddSingleton<ITel04Late, Tel04Late>();
        })
        .Map("tel04-first").WithHandler((ITel04Early tel04Early) => tel04Early.Write()).AsCommand().Done()
        .Map("tel04-second").WithHandler((ITel04Early tel04Early, ITel04Late tel04Late) =>
        {
          tel04Early.Write();
          tel04Late.Write();
        }).AsCommand().Done()
        .Build();

      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", firstTel04OtlpSink.Prefix);
      (await nuruApp.RunAsync(["tel04-first"])).ShouldBe(0);
      firstTel04OtlpSink.LogBody.ShouldContain("tel04 early");
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", secondTel04OtlpSink.Prefix);
      (await nuruApp.RunAsync(["tel04-second"])).ShouldBe(0);
      secondTel04OtlpSink.LogBody.ShouldContain("tel04 early");
      secondTel04OtlpSink.LogBody.ShouldContain("tel04 late");
    }

    public static async Task Should_export_command_span_from_UseTelemetry_alone()
    {
      using Tel04Environment tel04Environment = new();
      using Tel04OtlpSink tel04OtlpSink = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", tel04OtlpSink.Prefix);
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

      await Tel04Capture.RunProbeAsync();

      string[] paths = await tel04OtlpSink.WaitForPathsAsync("/v1/traces");
      paths.ShouldContain("/v1/traces");
    }

    public static async Task Should_export_to_signal_env_endpoint_when_set()
    {
      using Tel04Environment tel04Environment = new();
      using Tel04OtlpSink tel04OtlpSink = new();
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", tel04OtlpSink.Prefix);
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
      Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_TRACES_ENDPOINT", tel04OtlpSink.Prefix + "custom/traces");

      await Tel04Capture.RunProbeAsync();

      string[] paths = await tel04OtlpSink.WaitForPathsAsync("/custom/traces", "/v1/metrics", "/v1/logs");
      paths.ShouldContain("/custom/traces");
      paths.ShouldContain("/v1/metrics");
      paths.ShouldContain("/v1/logs");
      paths.ShouldNotContain("/v1/traces");
    }
  }

  public interface ITel04Early
  {
    void Write();
  }

  public sealed class Tel04Early(ILogger<Tel04Early> logger) : ITel04Early
  {
    private static readonly Action<ILogger, Exception?> LogEarly =
      LoggerMessage.Define(LogLevel.Information, new EventId(2), "tel04 early");

    public void Write() => LogEarly(logger, null);
  }

  public interface ITel04Late
  {
    void Write();
  }

  public sealed class Tel04Late(ILoggerFactory loggerFactory) : ITel04Late
  {
    private static readonly Action<ILogger, Exception?> LogLate =
      LoggerMessage.Define(LogLevel.Information, new EventId(3), "tel04 late");
    private readonly ILogger Logger = loggerFactory.CreateLogger("Tel04Late");

    public void Write() => LogLate(Logger, null);
  }

  public sealed class Tel04Environment : IDisposable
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

    public Tel04Environment()
    {
      foreach (string name in Names)
      {
        Saved[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, null);
      }
    }

    public void Dispose()
    {
      foreach (KeyValuePair<string, string?> entryKeyValuePair in Saved)
      {
        Environment.SetEnvironmentVariable(entryKeyValuePair.Key, entryKeyValuePair.Value);
      }
    }
  }

  public sealed class Tel04OtlpSink : IDisposable
  {
    private readonly HttpListener HttpListener = new();
    private readonly ConcurrentQueue<string> PathsConcurrentQueue = new();
    private readonly Task Loop;

    public Tel04OtlpSink()
    {
      int port = FreePort();
      Prefix = $"http://127.0.0.1:{port}/";
      HttpListener.Prefixes.Add(Prefix);
      HttpListener.Start();
      Loop = Task.Run(ServeAsync);
    }

    public string Prefix { get; }
    public string LogBody { get; private set; } = "";

    public async Task<string[]> WaitForPathsAsync(params string[] expected)
    {
      for (int attempt = 0; attempt < 200 && !expected.All(PathsConcurrentQueue.Contains); attempt++)
      {
        await Task.Delay(50);
      }

      return [.. PathsConcurrentQueue];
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

        PathsConcurrentQueue.Enqueue(httpListenerContext.Request.Url!.AbsolutePath);
        if (httpListenerContext.Request.Url.AbsolutePath == "/v1/logs")
        {
          using MemoryStream memoryStream = new();
          await httpListenerContext.Request.InputStream.CopyToAsync(memoryStream);
          LogBody += System.Text.Encoding.UTF8.GetString(memoryStream.ToArray());
        }
        else
        {
          await httpListenerContext.Request.InputStream.CopyToAsync(Stream.Null);
        }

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

  public static class Tel04Capture
  {
    private static readonly Action<ILogger, Exception?> LogProbe =
      LoggerMessage.Define(LogLevel.Information, new EventId(1, "Tel04Probe"), "tel04 probe ran");

    public static NuruApp? NuruApp { get; set; }

    public static async Task RunProbeAsync()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel04-probe")
          .WithHandler(Probe)
          .AsQuery()
          .Done()
        .Build();

      NuruApp = nuruApp;
      try
      {
        int exitCode = await nuruApp.RunAsync(["tel04-probe"]);
        exitCode.ShouldBe(0);
        testTerminal.OutputContains("ok").ShouldBeTrue();
      }
      finally
      {
        NuruApp = null;
      }
    }

    public static string Probe()
    {
      ILogger? logger = NuruApp?.LoggerFactory?.CreateLogger("Tel04");
      if (logger is not null)
        LogProbe(logger, null);
      return "ok";
    }
  }
}
