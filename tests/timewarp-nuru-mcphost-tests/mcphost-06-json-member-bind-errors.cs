#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins that a JSON member whose value fails inside the member (an unknown enum name in an array, a type
// mismatch in a nested object, a nested value that does not parse) is a bind error (task 530): exit 1 and
// error=Invalid in process, forwarded through the daemon and over McpHost, never a crash or Faulted. A
// handler exception stays Faulted.
// The CI multi-mode compilation must not contain a visible IResponseRenderer<SharedProblemDetails>, so the
// tests attach the renderer the generator would attach.
#endregion

#region Design
// Each case pairs the JSON with the "member: path" the message must name.
// Each Build() is its own app, and RunAsync is intercepted only beside its builder, so the tests use ExecuteAsync.
// A handler exception is not a bind error: in process it still escapes the CLI as itself.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.JsonMemberBindErrors
{
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using TimeWarp.Contracts;
using TimeWarp.Foundation.Types;
using TimeWarp.Nuru.Daemon;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostJsonMemberBindErrorsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostJsonMemberBindErrorsTests>();

  private const string UnknownEnum = """{"Steps":[{"Tool":"Delete"}]}""";
  private const string NestedMismatch = """{"Steps":[{"Tool":"Find"}],"Options":{"Limits":{"Max":"lots"}}}""";
  private const string UnparsableNested = """{"Steps":[{"Tool":"Find","Target":"not-a-guid"}]}""";
  private const string HandlerThrows = """{"Steps":[]}""";

  private static readonly (string Json, string Location)[] Cases =
  [
    (UnknownEnum, "Steps: $[0].Tool"),
    (NestedMismatch, "Options: $.Limits.Max"),
    (UnparsableNested, "Steps: $[0].Target")
  ];

  private static NuruApp CreateApp(TestTerminal testTerminal) =>
    NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("jb-app")
      .Map<JbBatchQuery>()
      .Build();

  private static NuruApp CreateRenderingApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("jb-app")
      .UseProblemRendererForErrors()
      .Map<JbBatchQuery>()
      .AddServeRoute()
      .Build();
    nuruApp.ProblemRenderer = (_, sharedProblemDetails) => Outline(sharedProblemDetails);
    return nuruApp;
  }

  private static string Outline(SharedProblemDetails sharedProblemDetails) =>
    $"error={sharedProblemDetails.Type}\nerrorMessage={sharedProblemDetails.Detail}";

  private static string Pattern(NuruApp nuruApp) =>
    nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern.StartsWith("jb-batch", StringComparison.Ordinal)).Pattern;

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }

  private static Task<CallToolResult> CallAsync(NuruApp nuruApp, string json)
  {
    EndpointCapability endpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == Pattern(nuruApp));
    return new NuruMcpToolInvoker(nuruApp).CallAsync(endpointCapability, Args(json));
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));

  public static async Task Should_return_an_invalid_value_bind_error_from_try_bind()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    foreach ((string json, string location) in Cases)
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      nuruApp.TryBind(Pattern(nuruApp), jsonDocument.RootElement, out _, out NuruBindError? nuruBindError).ShouldBeFalse(json);
      nuruBindError.ShouldNotBeNull();
      nuruBindError.NuruBindErrorKind.ShouldBe(NuruBindErrorKind.InvalidValue);
      nuruBindError.Key.ShouldBe(location.Split(':')[0]);
      nuruBindError.Message.ShouldStartWith($"Error: Invalid value for '{nuruBindError.Key}' on '{Pattern(nuruApp)}'. {location}: ");
      nuruBindError.Message.ShouldNotContain(" at ");
      nuruBindError.Message.ShouldNotContain("LineNumber");
    }
  }

  public static async Task Should_exit_1_with_plain_usage_errors_in_process()
  {
    foreach ((string json, string location) in Cases)
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = CreateApp(testTerminal);

      int exitCode = await nuruApp.ExecuteAsync(["jb-batch", "--json-args", json]);

      exitCode.ShouldBe(1, json);
      testTerminal.ErrorOutput.ShouldContain(location);
      testTerminal.ErrorOutput.ShouldContain("Error: Invalid value for");
      testTerminal.ErrorOutput.ShouldNotContain("Unhandled");
      testTerminal.ErrorOutput.ShouldNotContain(" at TimeWarp");
    }
  }

  public static async Task Should_render_invalid_problems_in_process_and_with_no_daemon()
  {
    foreach ((string json, string location) in Cases)
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = CreateRenderingApp(testTerminal);
      nuruApp.NuruRouteForwarder = null;

      (await nuruApp.ExecuteAsync(["jb-batch", "--json-args", json])).ShouldBe(1, json);
      testTerminal.ErrorOutput.ShouldContain("error=Invalid");
      testTerminal.ErrorOutput.ShouldContain(location);

      using TestTerminal noDaemonTestTerminal = new();
      NuruApp localNuruApp = CreateRenderingApp(noDaemonTestTerminal);
      (await localNuruApp.ExecuteAsync(["--no-daemon", "jb-batch", "--json-args", json])).ShouldBe(1, json);
      noDaemonTestTerminal.ErrorOutput.ShouldContain("error=Invalid");
      noDaemonTestTerminal.ErrorOutput.ShouldContain(location);
    }

    using TestTerminal faultedTestTerminal = new();
    NuruApp boomNuruApp = CreateRenderingApp(faultedTestTerminal);
    boomNuruApp.NuruRouteForwarder = null;
    InvalidOperationException thrownInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
      () => boomNuruApp.ExecuteAsync(["jb-batch", "--json-args", HandlerThrows]));
    thrownInvalidOperationException.Message.ShouldBe("no steps");
    faultedTestTerminal.ErrorOutput.ShouldNotContain("error=Invalid");
  }

  public static async Task Should_report_is_error_with_invalid_over_mcp()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateRenderingApp(testTerminal);
    nuruApp.NuruRouteForwarder = null;

    foreach ((string json, string location) in Cases)
    {
      CallToolResult callToolResult = await CallAsync(nuruApp, json);
      callToolResult.IsError.ShouldBe(true, json);
      Text(callToolResult).ShouldStartWith("error=Invalid\n");
      Text(callToolResult).ShouldContain(location);
    }

    CallToolResult boomCallToolResult = await CallAsync(nuruApp, HandlerThrows);
    boomCallToolResult.IsError.ShouldBe(true);
    Text(boomCallToolResult).ShouldBe("error=Faulted\nerrorMessage=no steps");
  }

  public static async Task Should_render_forwarded_failures_like_in_process_ones()
  {
    using TestTerminal servedTestTerminal = new();
    NuruApp servedNuruApp = CreateRenderingApp(servedTestTerminal);
    servedNuruApp.NuruRouteForwarder = null;
    NuruDaemonOptions nuruDaemonOptions = new()
    {
      SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-jb-").FullName, "jb.sock"),
      IdleTimeout = TimeSpan.Zero
    };
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task<int> server = Task.Run(() => NuruDaemonServer.RunAsync(servedNuruApp, nuruDaemonOptions, stopCancellationTokenSource.Token));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    for (int i = 0; i < 100 && await nuruDaemonClient.PingAsync(servedNuruApp) is null; i++)
      await Task.Delay(50);

    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = CreateRenderingApp(testTerminal);
      nuruApp.NuruRouteForwarder = null;

      foreach ((string json, string location) in Cases)
      {
        using TestTerminal hostTestTerminal = new();
        NuruApp hostNuruApp = CreateRenderingApp(hostTestTerminal);
        hostNuruApp.NuruRouteForwarder = nuruDaemonClient;

        CallToolResult forwardedCallToolResult = await CallAsync(hostNuruApp, json);
        CallToolResult inProcessCallToolResult = await CallAsync(nuruApp, json);
        forwardedCallToolResult.IsError.ShouldBe(true, json);
        Text(forwardedCallToolResult).ShouldBe(Text(inProcessCallToolResult));
        Text(forwardedCallToolResult).ShouldStartWith("error=Invalid\n");
        Text(forwardedCallToolResult).ShouldContain(location);

        (await hostNuruApp.ExecuteAsync(["jb-batch", "--json-args", json])).ShouldBe(1, json);
        hostTestTerminal.ErrorOutput.ShouldContain("error=Invalid");
        hostTestTerminal.ErrorOutput.ShouldContain(location);
      }

      using TestTerminal boomTestTerminal = new();
      NuruApp boomHostNuruApp = CreateRenderingApp(boomTestTerminal);
      boomHostNuruApp.NuruRouteForwarder = nuruDaemonClient;
      CallToolResult forwardedBoomCallToolResult = await CallAsync(boomHostNuruApp, HandlerThrows);
      forwardedBoomCallToolResult.IsError.ShouldBe(true);
      Text(forwardedBoomCallToolResult).ShouldBe("error=Faulted\nerrorMessage=no steps");
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    }
  }
}

[JsonConverter(typeof(JsonStringEnumConverter<JbTool>))]
public enum JbTool
{
  Find,
  Rename
}

public sealed class JbStep
{
  [TypeStemIdentifier("JSON member name that the bind error test asserts")]
  public JbTool Tool { get; set; }

  public Guid Target { get; set; }
}

public sealed class JbLimits
{
  public int Max { get; set; }
}

public sealed class JbOptions
{
  [TypeStemIdentifier("JSON member name that the bind error test asserts")]
  public JbLimits Limits { get; set; } = new();
}

[Operation("jb-batch", Description = "Run several steps")]
public sealed class JbBatchQuery : IQuery<string>
{
  public required IReadOnlyList<JbStep> Steps { get; set; }

  [TypeStemIdentifier("JSON member name that the bind error test asserts")]
  public JbOptions? Options { get; set; }

  public sealed class Handler : IRequestHandler<JbBatchQuery, string>
  {
    public ValueTask<string> Handle(JbBatchQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      if (query.Steps.Count == 0)
        throw new InvalidOperationException("no steps");

      return ValueTask.FromResult(string.Join(",", query.Steps.Select(jbStep => jbStep.Tool)));
    }
  }
}
}
