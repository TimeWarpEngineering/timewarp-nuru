#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the --capabilities route end to end, including that its output is valid JSON.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesIntegration
{

[TestTag("Capabilities")]
public class CapabilitiesIntegrationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesIntegrationTests>();

  public static async Task Should_output_valid_json_for_capabilities_route()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("mycommand").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--capabilities"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("\"endpoints\":").ShouldBeTrue("Should contain endpoints array");
    testTerminal.OutputContains("\"pattern\":").ShouldBeTrue("Should contain pattern field");
    testTerminal.OutputContains("\"kind\":").ShouldBeTrue("Should contain kind field");
  }

  public static async Task Should_include_user_commands_in_capabilities()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}").WithHandler((string env) => $"Deployed to {env}").WithDescription("Deploy to environment").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("deploy {env}").ShouldBeTrue("Should contain user command pattern");
    testTerminal.OutputContains("Deploy to environment").ShouldBeTrue("Should contain user command description");
  }

  public static async Task Should_exclude_hidden_routes_from_capabilities()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("mycommand").WithHandler(() => "user command").WithDescription("User command").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"--capabilities\"").ShouldBeFalse("Should not contain --capabilities");
    testTerminal.OutputContains("\"--help\"").ShouldBeFalse("Should not contain --help");
    testTerminal.OutputContains("\"--version,-v\"").ShouldBeFalse("Should not contain --version");
    testTerminal.OutputContains("\"exit\"").ShouldBeFalse("Should not contain exit");
    testTerminal.OutputContains("\"quit\"").ShouldBeFalse("Should not contain quit");
    testTerminal.OutputContains("\"__complete\"").ShouldBeFalse("Should not contain __complete");

    testTerminal.OutputContains("mycommand").ShouldBeTrue("Should contain user command");
  }

  public static async Task Should_show_correct_kind_for_query_command()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "status").WithDescription("Show status").AsQuery().Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"kind\": \"query\"").ShouldBeTrue("Should show query kind");
  }

  public static async Task Should_show_correct_kind_for_idempotent_command()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {key} {value}").WithHandler((string key, string value) => $"{key}={value}").WithDescription("Set a configuration value").AsIdempotentCommand().Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"kind\": \"idempotentCommand\"").ShouldBeTrue("Should show idempotentCommand kind");
  }

  public static async Task Should_include_typed_parameter_info()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("listen {port:int}").WithHandler((int port) => $"Listening on {port}").WithDescription("Listen on port").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"name\": \"port\"").ShouldBeTrue("Should contain parameter name");
    testTerminal.OutputContains("\"type\": \"int\"").ShouldBeTrue("Should contain parameter type");
  }

  public static async Task Should_include_option_info_with_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --output,-o {path}").WithHandler((string path) => $"Output to {path}").WithDescription("Build project").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"name\": \"output\"").ShouldBeTrue("Should contain option name");
    testTerminal.OutputContains("\"alias\": \"o\"").ShouldBeTrue("Should contain option alias");
  }

  public static async Task Should_output_capabilities_with_valid_structure()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--capabilities"]);

    exitCode.ShouldBe(0);

    testTerminal.OutputContains("\"name\":").ShouldBeTrue("Should contain name field");
    testTerminal.OutputContains("\"endpoints\":").ShouldBeTrue("Should contain endpoints array");

    testTerminal.OutputContains("\"version\":").ShouldBeTrue("Should contain version field");
  }

  public static async Task Should_parse_output_as_valid_json()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "ok").AsQuery().Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;

    using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(output);
    jsonDocument.RootElement.GetProperty("name").GetString().ShouldNotBeNullOrEmpty();
    jsonDocument.RootElement.GetProperty("version").GetString().ShouldNotBeNullOrEmpty();
    jsonDocument.RootElement.GetProperty("endpoints").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Array);
    System.Text.Json.JsonElement invocation = jsonDocument.RootElement.GetProperty("invocation");
    invocation.GetProperty("jsonArgs").GetString().ShouldBe("--json-args");
    invocation.GetProperty("stdin").GetString().ShouldBe("-");
    invocation.GetProperty("filePrefix").GetString().ShouldBe("@");
    invocation.GetProperty("merge").GetString().ShouldBe("argvOverridesJson");
    invocation.GetProperty("unknownKeys").GetString().ShouldBe("error");
  }

  public static async Task Should_deserialize_output_to_capabilities_response()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}").WithHandler((string name) => $"Hello {name}").WithDescription("Greet someone").AsQuery().Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    capabilitiesResponse.Endpoints.Count.ShouldBeGreaterThan(0);
    AssertStandardInvocation(capabilitiesResponse.Invocation);

    EndpointCapability greetEndpointCapability = capabilitiesResponse.Endpoints.First(endpointCapability => endpointCapability.Pattern.Contains("greet"));
    greetEndpointCapability.Kind.ShouldBe(EndpointKind.Query);
    greetEndpointCapability.Description.ShouldBe("Greet someone");
    greetEndpointCapability.Parameters.Count.ShouldBe(1);
    greetEndpointCapability.Parameters[0].Name.ShouldBe("name");
  }

  private static void AssertStandardInvocation(InvocationCapability? invocationCapability)
  {
    invocationCapability.ShouldNotBeNull();
    invocationCapability.JsonArgs.ShouldBe("--json-args");
    invocationCapability.Stdin.ShouldBe("-");
    invocationCapability.FilePrefix.ShouldBe("@");
    invocationCapability.Merge.ShouldBe("argvOverridesJson");
    invocationCapability.UnknownKeys.ShouldBe("error");
  }
}

}
