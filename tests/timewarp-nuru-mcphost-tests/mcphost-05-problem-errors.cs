#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins that tools/call bind failures and escaped exceptions go through the app's problem renderer (task
// 508-018), in process and forwarded to a served app's server.
// The CI multi-mode compilation must not contain a visible IResponseRenderer<SharedProblemDetails>, so the
// tests attach the renderer the generator would attach.
// InsufficientMemoryException derives from OutOfMemoryException and simulates allocation failure safely.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.McpHost.ProblemErrors
{
using System.Text.Json;
using ModelContextProtocol.Protocol;
using TimeWarp.Foundation.Types;
using TimeWarp.Nuru.Daemon;
using TimeWarp.Nuru.McpHost;

[TestTag("McpHost")]
public class McpHostProblemErrorsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<McpHostProblemErrorsTests>();

  private const string Greet = "mpe-greet {name}";
  private const string Allocation = "mpe-allocate {name}";
  private const string Boom = "mpe-boom {name}";

  private static NuruApp CreateApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("mpe-app")
      .Map("mpe-greet {name}").WithHandler((string name) => $"Hello, {name}!").AsQuery().Done()
      .Map("mpe-allocate {name}").WithHandler((string name) => name == "ok" ? "fine" : throw new InsufficientMemoryException("allocation failed")).AsCommand().Done()
      .Map("mpe-boom {name}").WithHandler((string name) => name == "ok" ? "fine" : throw new InvalidOperationException($"boom {name}")).AsCommand().Done()
      .Build();
    return nuruApp;
  }

  private static NuruApp CreateRenderingApp()
  {
    NuruApp nuruApp = CreateApp();
    nuruApp.ProblemRenderer = (_, sharedProblemDetails) => Outline(sharedProblemDetails);
    return nuruApp;
  }

  private static string Outline(SharedProblemDetails sharedProblemDetails) =>
    $"error={sharedProblemDetails.Type}\nerrorMessage={sharedProblemDetails.Detail}";

  private static Dictionary<string, JsonElement> Args(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone());
  }

  private static Task<CallToolResult> CallAsync(NuruApp nuruApp, string pattern, string json)
  {
    EndpointCapability endpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == pattern);
    return new NuruMcpToolInvoker(nuruApp).CallAsync(endpointCapability, Args(json));
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));

  public static async Task Should_render_a_bind_failure_through_the_problem_renderer()
  {
    NuruApp nuruApp = CreateRenderingApp();

    CallToolResult callToolResult = await CallAsync(nuruApp, Greet, """{"name":"Ada","nope":1}""");

    callToolResult.IsError.ShouldBe(true);
    Text(callToolResult).ShouldBe($"error=Invalid\nerrorMessage=Unknown key 'nope' for '{Greet}'. Known names: name.");
  }

  public static async Task Should_render_an_escaped_exception_as_faulted()
  {
    NuruApp nuruApp = CreateRenderingApp();

    CallToolResult callToolResult = await CallAsync(nuruApp, Boom, """{"name":"x"}""");

    callToolResult.IsError.ShouldBe(true);
    Text(callToolResult).ShouldBe("error=Faulted\nerrorMessage=boom x");
  }

  public static async Task Should_keep_plain_errors_without_a_problem_renderer()
  {
    NuruApp nuruApp = CreateApp();
    using JsonDocument badJsonDocument = JsonDocument.Parse("""{"name":"Ada","nope":1}""");
    nuruApp.TryBind(Greet, badJsonDocument.RootElement, out _, out NuruBindError? expectedNuruBindError).ShouldBeFalse();

    CallToolResult bindCallToolResult = await CallAsync(nuruApp, Greet, """{"name":"Ada","nope":1}""");
    Text(bindCallToolResult).ShouldBe(expectedNuruBindError!.Message);

    CallToolResult boomCallToolResult = await CallAsync(nuruApp, Boom, """{"name":"x"}""");
    Text(boomCallToolResult).ShouldBe("Error: boom x");
  }

  public static async Task Should_fall_back_to_plain_text_when_the_renderer_throws()
  {
    NuruApp nuruApp = CreateApp();
    nuruApp.ProblemRenderer = (_, _) => throw new InvalidOperationException("renderer broke");

    CallToolResult callToolResult = await CallAsync(nuruApp, Boom, """{"name":"x"}""");

    callToolResult.IsError.ShouldBe(true);
    Text(callToolResult).ShouldBe("Error: boom x");
  }

  public static async Task Should_return_allocation_failure_even_when_the_renderer_runs_out_of_memory()
  {
    NuruApp nuruApp = CreateApp();
    nuruApp.ProblemRenderer = (_, _) => throw new InsufficientMemoryException("renderer failed");

    CallToolResult callToolResult = await CallAsync(nuruApp, Allocation, """{"name":"x"}""");

    callToolResult.IsError.ShouldBe(true);
    Text(callToolResult).ShouldBe("Error: allocation failed");
  }

  public static async Task Should_render_forwarded_failures_like_in_process_ones()
  {
    NuruApp servedNuruApp = CreateRenderingApp();
    NuruDaemonOptions nuruDaemonOptions = new()
    {
      SocketPath = Path.Combine(Directory.CreateTempSubdirectory("nuru-mpe-").FullName, "mpe.sock"),
      IdleTimeout = TimeSpan.Zero
    };
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task<int> server = Task.Run(() => NuruDaemonServer.RunAsync(servedNuruApp, nuruDaemonOptions, stopCancellationTokenSource.Token));
    NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
    for (int i = 0; i < 100 && await nuruDaemonClient.PingAsync(servedNuruApp) is null; i++)
      await Task.Delay(50);

    try
    {
      NuruApp nuruApp = CreateRenderingApp();
      NuruApp hostNuruApp = CreateRenderingApp();
      hostNuruApp.NuruRouteForwarder = nuruDaemonClient;

      CallToolResult forwardedBindCallToolResult = await CallAsync(hostNuruApp, Greet, """{"name":"Ada","nope":1}""");
      CallToolResult localBindCallToolResult = await CallAsync(nuruApp, Greet, """{"name":"Ada","nope":1}""");
      forwardedBindCallToolResult.IsError.ShouldBe(true);
      Text(forwardedBindCallToolResult).ShouldBe(Text(localBindCallToolResult));
      Text(forwardedBindCallToolResult).ShouldStartWith("error=Invalid\n");

      CallToolResult forwardedBoomCallToolResult = await CallAsync(hostNuruApp, Boom, """{"name":"x"}""");
      CallToolResult localBoomCallToolResult = await CallAsync(nuruApp, Boom, """{"name":"x"}""");
      forwardedBoomCallToolResult.IsError.ShouldBe(true);
      Text(forwardedBoomCallToolResult).ShouldBe(Text(localBoomCallToolResult));
      Text(forwardedBoomCallToolResult).ShouldBe("error=Faulted\nerrorMessage=boom x");

      using JsonDocument allocationJsonDocument = JsonDocument.Parse("""{"name":"x"}""");
      NuruForwardResult allocationNuruForwardResult = await nuruDaemonClient.InvokeAsync(nuruApp, Allocation, allocationJsonDocument.RootElement);
      allocationNuruForwardResult.ExitCode.ShouldBe(1);
      allocationNuruForwardResult.ErrorOutput.TrimEnd().ShouldBe("error=Faulted\nerrorMessage=allocation failed");

      CallToolResult forwardedOkCallToolResult = await CallAsync(hostNuruApp, Boom, """{"name":"ok"}""");
      forwardedOkCallToolResult.IsError.ShouldBe(false);
      Text(forwardedOkCallToolResult).ShouldBe("fine");
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      (await server.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(0);
    }
  }
}
}
