#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins what AddServeRoute() generates (task 508-005): matched routes are offered to NuruApp.NuruRouteForwarder
// before behaviors and the handler, local-only routes and built-ins never are, and --daemon, --no-daemon,
// and --json-args behave as documented.
// Tests call NuruApp.ExecuteAsync because RunAsync interception needs the builder chain at the call site.
#endregion

#region Design
// The route used is the catalog pattern (EndpointCapability.Pattern), the key TryBind uses.
// A value that fails conversion ("abc" for an int) fails before the forwarder is asked.
// The standalone runfile doubles as a failing replacement server. Closing the listener before writing
// the ping reply guarantees the next connect fails while the accepted ping socket stays usable.
// The recording forwarder records each request and answers with a fixed result; null means run locally.
#endregion

#if !JARIBU_MULTI
if (args is ["fail-replacement", string marker])
{
  await File.AppendAllTextAsync(marker, "started");
  return 23;
}

return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.Forwarding
{
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TimeWarp.Nuru.Daemon;

[LocalOnly]
[NuruRoute("df-local-endpoint", Description = "Endpoint that never forwards")]
public sealed class DfLocalEndpointQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<DfLocalEndpointQuery, string>
  {
    public ValueTask<string> Handle(DfLocalEndpointQuery query, CancellationToken cancellationToken) => ValueTask.FromResult("local endpoint");
  }
}

[NuruRoute("df-remote-endpoint", Description = "Endpoint that forwards")]
public sealed class DfRemoteEndpointQuery : IQuery<string>
{
  [Parameter(Description = "A value")]
  public string Value { get; set; } = "";

  public sealed class Handler : IRequestHandler<DfRemoteEndpointQuery, string>
  {
    public ValueTask<string> Handle(DfRemoteEndpointQuery query, CancellationToken cancellationToken) => ValueTask.FromResult($"local {query?.Value}");
  }
}

public sealed class RecordingForwarder(NuruForwardResult? nuruForwardResult) : INuruRouteForwarder
{
  public System.Collections.ObjectModel.Collection<NuruForwardRequest> RequestsCollection { get; } = [];

  public Task<NuruForwardResult> ForwardAsync(NuruApp nuruApp, NuruForwardRequest nuruForwardRequest, CancellationToken cancellationToken)
  {
    RequestsCollection.Add(nuruForwardRequest);
    return Task.FromResult(nuruForwardResult ?? NuruForwardResult.RunHere());
  }
}

[TestTag("Daemon")]
public class DaemonForwardingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonForwardingTests>();

  private static readonly NuruForwardResult ServerNuruForwardResult = new(7, "from server\n", "server warning\n");

  private static NuruApp CreateApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("df-app")
      .Map("df-greet {name}").WithHandler((string name) => $"local {name}").AsQuery().Done()
      .Map("df-count {n:int}").WithHandler((int n) => n * 2).AsQuery().Done()
      .Map("df-here").WithHandler(() => "here").AsQuery().LocalOnly().Done()
      .Map<DfLocalEndpointQuery>()
      .Map<DfRemoteEndpointQuery>()
      .AddServeRoute()
      .Build();
    return nuruApp;
  }

#if !JARIBU_MULTI
  public static async Task Should_start_a_replacement_when_the_listener_disappears_after_ping()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    string build = JsonEncodedText.Encode(NuruDaemonPaths.GetBuildId(nuruApp)).ToString();
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(15));
    CancellationToken cancellationToken = timeoutCancellationTokenSource.Token;

    foreach (NuruForwardMode nuruForwardMode in new[] { NuruForwardMode.Require, NuruForwardMode.Auto })
    {
      string directory = Directory.CreateTempSubdirectory("nuru-retry-").FullName;
      try
      {
        string path = Path.Combine(directory, "app.sock");
        string marker = Path.Combine(directory, "launch");
        NuruDaemonOptions nuruDaemonOptions = new()
        {
          SocketPath = path,
          AutoStart = nuruForwardMode == NuruForwardMode.Auto,
          ServeArguments = ["fail-replacement", marker]
        };
        using Socket listenerSocket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listenerSocket.Bind(new UnixDomainSocketEndPoint(path));
        listenerSocket.Listen();
        NuruDaemonClient nuruDaemonClient = new(nuruDaemonOptions);
        NuruForwardRequest nuruForwardRequest = NuruForwardRequest.ForArgs("df-greet {name}", ["df-greet", "bob"], null, nuruForwardMode);
        Task<NuruForwardResult> call = nuruDaemonClient.ForwardAsync(nuruApp, nuruForwardRequest, cancellationToken);
        using Socket socket = await listenerSocket.AcceptAsync(cancellationToken);
        await using NetworkStream networkStream = new(socket);
        using StreamReader streamReader = new(networkStream, Encoding.UTF8, leaveOpen: true);
        (await streamReader.ReadLineAsync(cancellationToken) ?? "").ShouldContain("\"ping\"");
        File.Delete(path);
        listenerSocket.Close();
        string ping = $$"""{"ok":true,"build":"{{build}}"}""";
        await networkStream.WriteAsync(Encoding.UTF8.GetBytes(ping + "\n"), cancellationToken);

        NuruForwardResult nuruForwardResult = await call;
        (await File.ReadAllTextAsync(marker, cancellationToken)).ShouldBe("started");
        if (nuruForwardMode == NuruForwardMode.Require)
        {
          nuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.NotStarted);
          nuruForwardResult.ErrorOutput.ShouldStartWith("Error: the df-app server became unreachable");
          nuruForwardResult.ErrorOutput.ShouldContain("exited with code 23");
          nuruForwardResult.ErrorOutput.ShouldNotContain(". Error:");
        }
        else
        {
          nuruForwardResult.NuruForwardOutcome.ShouldBe(NuruForwardOutcome.RunHere);
        }
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }
  }
#endif

  public static async Task Should_attach_the_daemon_client()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    nuruApp.NuruRouteForwarder.ShouldBeOfType<NuruDaemonClient>();
    await Task.CompletedTask;
  }

  public static async Task Should_forward_a_matched_route_and_print_the_server_result()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    int exitCode = await nuruApp.ExecuteAsync(["df-greet", "bob"]);

    exitCode.ShouldBe(7);
    testTerminal.Output.ShouldContain("from server");
    testTerminal.Output.ShouldNotContain("local bob");
    testTerminal.ErrorOutput.ShouldContain("server warning");
    recordingForwarder.RequestsCollection.Count.ShouldBe(1);
    NuruForwardRequest nuruForwardRequest = recordingForwarder.RequestsCollection[0];
    nuruForwardRequest.Route.ShouldBe("df-greet {name}");
    nuruForwardRequest.Args.ShouldBe(["df-greet", "bob"]);
    nuruForwardRequest.JsonArguments.ShouldBeNull();
    nuruForwardRequest.NuruForwardMode.ShouldBe(NuruForwardMode.Auto);
  }

  public static async Task Should_forward_endpoint_routes()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-remote-endpoint", "x"])).ShouldBe(7);
    recordingForwarder.RequestsCollection.Single().Route.ShouldBe(nuruApp.CapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Description == "Endpoint that forwards").Pattern);
  }

  public static async Task Should_run_locally_when_the_forwarder_declines()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(nuruForwardResult: null);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-greet", "bob"])).ShouldBe(0);
    testTerminal.Output.ShouldContain("local bob");
    recordingForwarder.RequestsCollection.Count.ShouldBe(1);
  }

  public static async Task Should_pass_require_mode_for_daemon_flag_and_remove_it()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["--daemon", "df-greet", "bob"])).ShouldBe(7);
    NuruForwardRequest nuruForwardRequest = recordingForwarder.RequestsCollection.Single();
    nuruForwardRequest.NuruForwardMode.ShouldBe(NuruForwardMode.Require);
    nuruForwardRequest.Args.ShouldBe(["df-greet", "bob"]);
  }

  public static async Task Should_run_locally_with_no_daemon_flag()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-greet", "--no-daemon", "bob"])).ShouldBe(0);
    testTerminal.Output.ShouldContain("local bob");
    recordingForwarder.RequestsCollection.ShouldBeEmpty();
  }

  public static async Task Should_never_forward_local_only_routes_or_built_ins()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-here"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["df-local-endpoint"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["--version"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["--capabilities"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["--help"])).ShouldBe(0);

    recordingForwarder.RequestsCollection.ShouldBeEmpty();
    testTerminal.Output.ShouldContain("here");
    testTerminal.Output.ShouldContain("local endpoint");
  }

  public static async Task Should_keep_parse_errors_local()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-count", "abc"])).ShouldNotBe(0);
    recordingForwarder.RequestsCollection.ShouldBeEmpty();
  }

  public static async Task Should_forward_json_args_with_the_resolved_object()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    RecordingForwarder recordingForwarder = new(ServerNuruForwardResult);
    nuruApp.NuruRouteForwarder = recordingForwarder;

    (await nuruApp.ExecuteAsync(["df-greet", "--json-args", """{"name":"amy"}"""])).ShouldBe(7);
    NuruForwardRequest nuruForwardRequest = recordingForwarder.RequestsCollection.Single();
    nuruForwardRequest.Route.ShouldBe("df-greet {name}");
    nuruForwardRequest.JsonArguments.ShouldBe("""{"name":"amy"}""");
    nuruForwardRequest.Args.ShouldBe(["df-greet", "--json-args", """{"name":"amy"}"""]);
  }

  public static async Task Should_run_every_route_locally_when_the_forwarder_is_removed()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    nuruApp.NuruRouteForwarder = null;

    (await nuruApp.ExecuteAsync(["df-greet", "bob"])).ShouldBe(0);
    testTerminal.Output.ShouldContain("local bob");
    nuruApp.NuruRouteForwarder.ShouldBeNull();
  }

  public static async Task Should_carry_local_only_in_the_catalog()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;

    catalogCapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "df-here").LocalOnly.ShouldBe(true);
    catalogCapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "df-local-endpoint").LocalOnly.ShouldBe(true);
    catalogCapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "df-greet {name}").LocalOnly.ShouldBeNull();
    catalogCapabilitiesResponse.Endpoints.Single(endpointCapability => endpointCapability.Pattern == "df-remote-endpoint").LocalOnly.ShouldBeNull();

    (await nuruApp.ExecuteAsync(["--capabilities"])).ShouldBe(0);
    testTerminal.Output.ShouldContain("\"localOnly\": true");
  }

  public static async Task Should_list_the_serve_routes_in_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    (await nuruApp.ExecuteAsync(["--help"])).ShouldBe(0);
    testTerminal.Output.ShouldContain("serve --status | --stop");
    testTerminal.Output.ShouldContain("--daemon | --no-daemon");
  }

  public static async Task Should_report_a_stopped_server_from_the_serve_routes()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);
    string socket = Path.Combine(Directory.CreateTempSubdirectory("nuru-df-").FullName, "df.sock");
    string? previous = Environment.GetEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable);
    Environment.SetEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable, socket);
    try
    {
      (await nuruApp.ExecuteAsync(["serve", "--status"])).ShouldBe(1);
      testTerminal.Output.ShouldContain("df-app server is not running");
      (await nuruApp.ExecuteAsync(["serve", "--stop"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("df-app server is not running.");
    }
    finally
    {
      Environment.SetEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable, previous);
    }
  }

  public static async Task Should_peel_forwarding_flags_before_the_separator_only()
  {
    NuruForwarding.PeelFlags(["a", "--daemon", "b"], out NuruForwardMode requireNuruForwardMode).ShouldBe(["a", "b"]);
    requireNuruForwardMode.ShouldBe(NuruForwardMode.Require);

    NuruForwarding.PeelFlags(["--daemon", "a", "--no-daemon"], out NuruForwardMode neverNuruForwardMode).ShouldBe(["a"]);
    neverNuruForwardMode.ShouldBe(NuruForwardMode.Never);

    NuruForwarding.PeelFlags(["a", "--", "--daemon"], out NuruForwardMode autoNuruForwardMode).ShouldBe(["a", "--", "--daemon"]);
    autoNuruForwardMode.ShouldBe(NuruForwardMode.Auto);
    await Task.CompletedTask;
  }
}
}
