#!/usr/bin/env -S dotnet --
#:include otlp-traces.cs
#region Purpose
// Proves dev exports one command span, exports nothing without an endpoint,
// and that each workflow stage helper span is a child of the workflow span.
#endregion

#region Design
// The short command is the real dev CLI: workflow --mode not-a-mode throws
// inside the handler, so TelemetryBehavior exports a single workflow span.
// Stage children use WorkflowStageSpan, the same helper as dev workflow,
// from a small in-process app. A full pipeline is not required.
// The sink is a loopback OTLP/HTTP listener. TRACEPARENT is a fixed header.
#endregion

if (args.Length > 0 && string.Equals(args[0], "stages", StringComparison.Ordinal))
{
  return await RunStagesAppAsync();
}

if (args.Length > 0 && string.Equals(args[0], "aot", StringComparison.Ordinal))
{
  return await RunAotHarnessAsync();
}

return await RunHarnessAsync();

static async Task<int> RunHarnessAsync()
{
  string repoRoot = Directory.GetCurrentDirectory();
  string devPath = Path.Combine(repoRoot, "tools", "dev-cli", "dev.cs");
  string proofPath = Path.Combine(repoRoot, "tools", "dev-cli", "telemetry-proof", "proof.cs");
  if (!File.Exists(devPath) || !File.Exists(proofPath))
  {
    Terminal.WriteErrorLine("Run this proof from the repository root.");
    return 1;
  }

  const string ExpectedTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
  const string ExpectedParentSpanId = "00f067aa0ba902b7";
  string traceparent = $"00-{ExpectedTraceId}-{ExpectedParentSpanId}-01";

  using ProofSink proofSink = new();
  proofSink.TakeTraces();
  ProofRun commandProofRun = await RunCommandAsync(
    repoRoot,
    "dotnet",
    [devPath, "workflow", "--mode", "not-a-mode"],
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
      ["OTEL_EXPORTER_OTLP_ENDPOINT"] = proofSink.Prefix,
      ["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf",
      ["TRACEPARENT"] = traceparent,
    },
    TimeSpan.FromMinutes(10));

  if (commandProofRun.ExitCode == 0)
  {
    Terminal.WriteErrorLine("dev workflow --mode not-a-mode exited 0.");
    Terminal.WriteErrorLine(Tail(commandProofRun.Stderr));
    return 1;
  }

  List<byte[]> commandBodies = proofSink.TakeTraces();
  if (commandBodies.Count == 0)
  {
    Terminal.WriteErrorLine("endpoint set: no /v1/traces post");
    Terminal.WriteErrorLine(Tail(commandProofRun.Stdout));
    Terminal.WriteErrorLine(Tail(commandProofRun.Stderr));
    return 1;
  }

  List<ProofSpan> commandSpans = DecodeAll(commandBodies);
  ProofSpan workflowProofSpan = ExpectSingle(commandSpans, "workflow");
  Expect(string.Equals(workflowProofSpan.TraceId, ExpectedTraceId, StringComparison.Ordinal), $"trace id {workflowProofSpan.TraceId}");
  Expect(string.Equals(workflowProofSpan.ParentSpanId, ExpectedParentSpanId, StringComparison.Ordinal), $"parent span id {workflowProofSpan.ParentSpanId}");
  Expect(string.Equals(workflowProofSpan.ServiceName, "timewarp-nuru-dev", StringComparison.Ordinal), $"service {workflowProofSpan.ServiceName}");
  Expect(workflowProofSpan.StatusCode == 2, $"command status {workflowProofSpan.StatusCode}");
  Expect(string.Equals(Attribute(workflowProofSpan, "error.type"), "ArgumentException", StringComparison.Ordinal), "error.type");
  Expect(string.IsNullOrEmpty(workflowProofSpan.StatusMessage), "command status message");
  RejectSecrets(workflowProofSpan);
  Terminal.WriteLine("command span: one workflow span, parented to TRACEPARENT, error.type ArgumentException");

  ProofRun silentProofRun = await RunCommandAsync(
    repoRoot,
    "dotnet",
    [devPath, "workflow", "--mode", "not-a-mode"],
    new Dictionary<string, string>(StringComparer.Ordinal),
    TimeSpan.FromMinutes(3));
  if (silentProofRun.ExitCode == 0)
  {
    Terminal.WriteErrorLine("unset-endpoint run exited 0.");
    return 1;
  }

  List<byte[]> silentBodies = proofSink.TakeTraces();
  if (silentBodies.Count != 0)
  {
    Terminal.WriteErrorLine($"unset endpoint exported {silentBodies.Count} trace post(s).");
    return 1;
  }

  Terminal.WriteLine("unset endpoint: no trace export");

  ProofRun stagesProofRun = await RunCommandAsync(
    repoRoot,
    "dotnet",
    [proofPath, "stages"],
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
      ["OTEL_EXPORTER_OTLP_ENDPOINT"] = proofSink.Prefix,
      ["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf",
    },
    TimeSpan.FromMinutes(10));
  if (stagesProofRun.ExitCode != 0)
  {
    Terminal.WriteErrorLine("stage app failed");
    Terminal.WriteErrorLine(Tail(stagesProofRun.Stdout));
    Terminal.WriteErrorLine(Tail(stagesProofRun.Stderr));
    return 1;
  }

  List<byte[]> stageBodies = proofSink.TakeTraces();
  if (stageBodies.Count == 0)
  {
    Terminal.WriteErrorLine("stage app exported no traces");
    Terminal.WriteErrorLine(Tail(stagesProofRun.Stdout));
    Terminal.WriteErrorLine(Tail(stagesProofRun.Stderr));
    return 1;
  }

  List<ProofSpan> stageSpans = DecodeAll(stageBodies);
  ProofSpan pipelineProofSpan = ExpectSingle(stageSpans, "workflow");
  Expect(string.Equals(pipelineProofSpan.ServiceName, "timewarp-nuru-dev", StringComparison.Ordinal), $"stage service {pipelineProofSpan.ServiceName}");
  Expect(string.Equals(Attribute(pipelineProofSpan, "ProcessorCount"), Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal), "ProcessorCount");
  Expect(pipelineProofSpan.StatusCode == 1, $"pipeline status {pipelineProofSpan.StatusCode}");

  string[] prStages = ["attestation", "clean", "build", "verify-samples", "test"];
  string[] releaseStages = ["tag-gate", "check-version", "locate-run", "download-artifact", "verify", "push"];
  Expect(stageSpans.Count == 1 + prStages.Length + releaseStages.Length, $"span count {stageSpans.Count}");
  ExpectChildren(stageSpans, pipelineProofSpan, "pr", prStages, failingStage: null);
  ExpectChildren(stageSpans, pipelineProofSpan, "release", releaseStages, failingStage: "push");
  Terminal.WriteLine("stage spans: workflow parent plus one child per pr and release stage");
  Terminal.WriteLine("proof ok");
  return 0;
}

static Task<int> RunStagesAppAsync()
{
  NuruApp nuruApp = NuruApp.CreateBuilder()
    .UseTelemetry(options => options.ServiceName = "timewarp-nuru-dev")
    .Map("workflow")
      .WithHandler(static () =>
      {
        DevCli.WorkflowStageSpan.TagPipeline(Activity.Current);
        StageProof.Emit("pr", ["attestation", "clean", "build", "verify-samples", "test"], failingStage: null);
        StageProof.Emit("release", ["tag-gate", "check-version", "locate-run", "download-artifact", "verify", "push"], failingStage: "push");
      })
      .AsCommand()
      .Done()
    .Build();

  return nuruApp.RunAsync(["workflow"]);
}

static void ExpectChildren(List<ProofSpan> spans, ProofSpan pipeline, string mode, string[] stages, string? failingStage)
{
  foreach (string stage in stages)
  {
    ProofSpan proofSpan = spans.Single(candidate =>
      string.Equals(candidate.Name, stage, StringComparison.Ordinal)
      && string.Equals(Attribute(candidate, "ci.mode"), mode, StringComparison.Ordinal));
    Expect(string.Equals(proofSpan.TraceId, pipeline.TraceId, StringComparison.Ordinal), $"{stage} trace");
    Expect(string.Equals(proofSpan.ParentSpanId, pipeline.SpanId, StringComparison.Ordinal), $"{stage} parent");
    Expect(string.Equals(Attribute(proofSpan, "ci.stage"), stage, StringComparison.Ordinal), $"{stage} ci.stage");
    RejectSecrets(proofSpan);
    if (string.Equals(stage, failingStage, StringComparison.Ordinal))
    {
      Expect(proofSpan.StatusCode == 2, $"{stage} status");
      Expect(string.Equals(Attribute(proofSpan, "error.type"), "PipelineAbort", StringComparison.Ordinal), $"{stage} error.type");
      Expect(string.IsNullOrEmpty(proofSpan.StatusMessage), $"{stage} status message");
    }
    else
    {
      Expect(proofSpan.StatusCode == 1, $"{stage} status {proofSpan.StatusCode}");
      Expect(!proofSpan.Attributes.ContainsKey("error.type"), $"{stage} error.type");
    }
  }
}

static ProofSpan ExpectSingle(List<ProofSpan> spans, string name)
{
  List<ProofSpan> matches = [.. spans.Where(span => string.Equals(span.Name, name, StringComparison.Ordinal))];
  Expect(matches.Count == 1, $"expected one {name} span, found {matches.Count} among [{string.Join(", ", spans.Select(span => span.Name))}]");
  return matches[0];
}

static string? Attribute(ProofSpan span, string key)
{
  span.Attributes.TryGetValue(key, out string? value);
  return value;
}

static void RejectSecrets(ProofSpan span)
{
  foreach (KeyValuePair<string, string> attributeKeyValuePair in span.Attributes)
  {
    Expect(!string.Equals(attributeKeyValuePair.Key, "error.message", StringComparison.Ordinal), "error.message");
    Expect(!attributeKeyValuePair.Key.Contains("api", StringComparison.OrdinalIgnoreCase), attributeKeyValuePair.Key);
    Expect(!attributeKeyValuePair.Key.Contains("token", StringComparison.OrdinalIgnoreCase), attributeKeyValuePair.Key);
    Expect(!attributeKeyValuePair.Key.Contains("argv", StringComparison.OrdinalIgnoreCase), attributeKeyValuePair.Key);
    Expect(!attributeKeyValuePair.Value.Contains("not-a-mode", StringComparison.Ordinal), attributeKeyValuePair.Key);
    Expect(!attributeKeyValuePair.Value.Contains("4bf92f3577b34da6a3ce929d0e0e4736", StringComparison.Ordinal), attributeKeyValuePair.Key);
  }
}

static void Expect(bool condition, string message)
{
  if (!condition)
  {
    throw new InvalidOperationException(message);
  }
}

static List<ProofSpan> DecodeAll(IReadOnlyList<byte[]> bodies)
{
  List<ProofSpan> spans = [];
  foreach (byte[] body in bodies)
  {
    spans.AddRange(OtlpTraces.Read(body));
  }

  return spans;
}

static async Task<int> RunAotHarnessAsync()
{
  string repoRoot = Directory.GetCurrentDirectory();
  string devBinary = Path.Combine(repoRoot, "bin", "dev");
  if (!File.Exists(devBinary))
  {
    Terminal.WriteErrorLine($"missing {devBinary}");
    return 1;
  }

  const string ExpectedTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
  const string ExpectedParentSpanId = "00f067aa0ba902b7";
  string traceparent = $"00-{ExpectedTraceId}-{ExpectedParentSpanId}-01";
  using ProofSink proofSink = new();
  proofSink.TakeTraces();
  ProofRun commandProofRun = await RunCommandAsync(
    repoRoot,
    devBinary,
    ["workflow", "--mode", "not-a-mode"],
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
      ["OTEL_EXPORTER_OTLP_ENDPOINT"] = proofSink.Prefix,
      ["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf",
      ["TRACEPARENT"] = traceparent,
    },
    TimeSpan.FromMinutes(2));

  if (commandProofRun.ExitCode == 0)
  {
    Terminal.WriteErrorLine("bin/dev exited 0.");
    Terminal.WriteErrorLine(Tail(commandProofRun.Stderr));
    return 1;
  }

  List<ProofSpan> commandSpans = DecodeAll(proofSink.TakeTraces());
  ProofSpan workflowProofSpan = ExpectSingle(commandSpans, "workflow");
  Expect(string.Equals(workflowProofSpan.TraceId, ExpectedTraceId, StringComparison.Ordinal), $"aot trace id {workflowProofSpan.TraceId}");
  Expect(string.Equals(workflowProofSpan.ParentSpanId, ExpectedParentSpanId, StringComparison.Ordinal), $"aot parent span id {workflowProofSpan.ParentSpanId}");
  Expect(string.Equals(workflowProofSpan.ServiceName, "timewarp-nuru-dev", StringComparison.Ordinal), $"aot service {workflowProofSpan.ServiceName}");
  Expect(string.Equals(Attribute(workflowProofSpan, "error.type"), "ArgumentException", StringComparison.Ordinal), "aot error.type");
  RejectSecrets(workflowProofSpan);

  ProofRun silentProofRun = await RunCommandAsync(
    repoRoot,
    devBinary,
    ["workflow", "--mode", "not-a-mode"],
    new Dictionary<string, string>(StringComparer.Ordinal),
    TimeSpan.FromMinutes(1));
  if (silentProofRun.ExitCode == 0 || proofSink.TakeTraces().Count != 0)
  {
    Terminal.WriteErrorLine("aot unset endpoint exported or exited 0.");
    return 1;
  }

  Terminal.WriteLine("aot bin/dev: one workflow span, parented to TRACEPARENT; unset endpoint exports nothing");
  return 0;
}

static async Task<ProofRun> RunCommandAsync(
  string repoRoot,
  string executable,
  IReadOnlyList<string> arguments,
  Dictionary<string, string> environment,
  TimeSpan timeout)
{
  ShellBuilder commandShellBuilder = Shell.Builder(executable)
    .WithArguments([.. arguments])
    .WithWorkingDirectory(repoRoot)
    .WithNoValidation()
    .WithTimeout(timeout);

  foreach (System.Collections.DictionaryEntry dictionaryEntry in Environment.GetEnvironmentVariables())
  {
    if (dictionaryEntry.Key is not string key)
    {
      continue;
    }

    if (key.StartsWith("OTEL_", StringComparison.Ordinal) || key is "TRACEPARENT" or "TRACESTATE")
    {
      commandShellBuilder = commandShellBuilder.WithEnvironmentVariable(key, null);
    }
  }

  foreach (KeyValuePair<string, string> keyValuePair in environment)
  {
    commandShellBuilder = commandShellBuilder.WithEnvironmentVariable(keyValuePair.Key, keyValuePair.Value);
  }

  CommandOutput commandOutput = await commandShellBuilder.CaptureAsync();
  if (commandOutput.TimedOut)
  {
    throw new InvalidOperationException($"timed out: {executable} {string.Join(' ', arguments)}");
  }

  return new ProofRun(commandOutput.ExitCode, commandOutput.Stdout, commandOutput.Stderr, []);
}

static string Tail(string text)
{
  if (text.Length <= 4000)
  {
    return text;
  }

  return text[^4000..];
}

sealed record ProofRun(int ExitCode, string Stdout, string Stderr, IReadOnlyList<byte[]> Traces);

static class StageProof
{
  internal static void Emit(string mode, string[] stages, string? failingStage)
  {
    foreach (string stage in stages)
    {
      using DevCli.WorkflowStageSpan.Scope scope = DevCli.WorkflowStageSpan.Begin(mode, stage, stage);
      if (string.Equals(stage, failingStage, StringComparison.Ordinal))
      {
        scope.Fail(DevCli.WorkflowStageSpan.PipelineAbort);
        continue;
      }

      scope.Succeed();
    }
  }
}

sealed class ProofSpan
{
  internal required string Name { get; init; }
  internal required string TraceId { get; init; }
  internal required string SpanId { get; init; }
  internal required string ParentSpanId { get; init; }
  internal required string ServiceName { get; init; }
  internal required int StatusCode { get; init; }
  internal required string StatusMessage { get; init; }
  internal required Dictionary<string, string> Attributes { get; init; }
}

sealed class ProofSink : IDisposable
{
  private readonly HttpListener HttpListener = new();
  private readonly List<byte[]> Bodies = [];
  private readonly Task Loop;

  internal ProofSink()
  {
    using TcpListener probeTcpListener = new(IPAddress.Loopback, 0);
    probeTcpListener.Start();
    int port = ((IPEndPoint)probeTcpListener.LocalEndpoint).Port;
    probeTcpListener.Stop();
    Prefix = $"http://127.0.0.1:{port}/";
    HttpListener.Prefixes.Add(Prefix);
    HttpListener.Start();
    Loop = Task.Run(ServeAsync);
  }

  internal string Prefix { get; }

  internal int TracePosts
  {
    get
    {
      lock (Bodies)
      {
        return Bodies.Count;
      }
    }
  }

  public void Dispose()
  {
    HttpListener.Close();
    try
    {
      Loop.Wait(TimeSpan.FromSeconds(2));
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

      byte[] body = await ReadBodyAsync(httpListenerContext.Request);
      if (string.Equals(httpListenerContext.Request.Url?.AbsolutePath, "/v1/traces", StringComparison.Ordinal))
      {
        lock (Bodies)
        {
          Bodies.Add(body);
        }
      }

      httpListenerContext.Response.StatusCode = 200;
      httpListenerContext.Response.Close();
    }
  }

  internal List<byte[]> TakeTraces()
  {
    lock (Bodies)
    {
      List<byte[]> copy = [.. Bodies];
      Bodies.Clear();
      return copy;
    }
  }

  private static async Task<byte[]> ReadBodyAsync(HttpListenerRequest httpListenerRequest)
  {
    using MemoryStream rawMemoryStream = new();
    await httpListenerRequest.InputStream.CopyToAsync(rawMemoryStream);
    byte[] body = rawMemoryStream.ToArray();
    if (!string.Equals(httpListenerRequest.Headers["Content-Encoding"], "gzip", StringComparison.OrdinalIgnoreCase))
    {
      return body;
    }

    using MemoryStream sourceMemoryStream = new(body);
    using System.IO.Compression.GZipStream gZipStream = new(sourceMemoryStream, System.IO.Compression.CompressionMode.Decompress);
    using MemoryStream decodedMemoryStream = new();
    gZipStream.CopyTo(decodedMemoryStream);
    return decodedMemoryStream.ToArray();
  }
}
