#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 464: Examples support for route help and capabilities.
// Validates that [NuruRouteExample] (Endpoint DSL) and .WithExample() (Fluent DSL) surface
// as an "examples" array on the endpoint's capabilities JSON entry, and that the property
// is omitted entirely (not emitted as null/empty) for routes with no examples - keeping the
// JSON shape byte-identical to before this feature existed for unannotated routes.
#endregion

#region Design
// An endpoint with no examples must not emit an "examples" key: DefaultIgnoreCondition.WhenWritingNull on the
// serializer context omits null properties.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Capabilities
{

[TestTag("Capabilities")]
public class CapabilitiesExamplesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesExamplesTests>();

  public static async Task Should_roundtrip_example_capability_dto()
  {
    CapabilitiesResponse originalCapabilitiesResponse = new()
    {
      Name = "mytool",
      Version = "1.0.0",
      Endpoints =
      [
        new EndpointCapability
        {
          Pattern = "cap06-deploy {env}",
          GroupPath = [],
          Kind = EndpointKind.Command,
          Parameters = [],
          Options = [],
          Examples =
          [
            new ExampleCapability { Command = "cap06-deploy prod", Description = "Deploy to production" },
            new ExampleCapability { Command = "cap06-deploy staging --dry-run" }
          ]
        }
      ]
    };

    string json = System.Text.Json.JsonSerializer.Serialize(originalCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    CapabilitiesResponse? roundtrippedCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    roundtrippedCapabilitiesResponse.ShouldNotBeNull();
    EndpointCapability endpointCapability = roundtrippedCapabilitiesResponse.Endpoints[0];
    endpointCapability.Examples.ShouldNotBeNull();
    endpointCapability.Examples!.Count.ShouldBe(2);
    endpointCapability.Examples[0].Command.ShouldBe("cap06-deploy prod");
    endpointCapability.Examples[0].Description.ShouldBe("Deploy to production");
    endpointCapability.Examples[1].Command.ShouldBe("cap06-deploy staging --dry-run");
    endpointCapability.Examples[1].Description.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_include_examples_array_for_endpoint_declared_via_attribute()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Cap06DeployEndpoint>()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability deployEndpointCapability = capabilitiesResponse.Endpoints.First(e => e.Pattern.Contains("cap06-deploy"));
    deployEndpointCapability.Examples.ShouldNotBeNull("Endpoint with [NuruRouteExample] should have Examples");
    deployEndpointCapability.Examples!.Count.ShouldBe(2);
    deployEndpointCapability.Examples.ShouldContain(e => e.Command == "cap06-deploy prod" && e.Description == "Deploy to production");
    deployEndpointCapability.Examples.ShouldContain(e => e.Command == "cap06-deploy staging --dry-run" && e.Description == null);
  }

  public static async Task Should_include_examples_array_for_fluent_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cap06-fluent-cmd")
        .WithHandler(() => "ok")
        .WithExample("cap06-fluent-cmd --verbose", "Run verbosely")
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability endpointCapability = capabilitiesResponse.Endpoints.First(e => e.Pattern.Contains("cap06-fluent-cmd"));
    endpointCapability.Examples.ShouldNotBeNull();
    endpointCapability.Examples!.Count.ShouldBe(1);
    endpointCapability.Examples[0].Command.ShouldBe("cap06-fluent-cmd --verbose");
    endpointCapability.Examples[0].Description.ShouldBe("Run verbosely");
  }

  public static async Task Should_omit_examples_property_for_route_with_no_examples()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cap06-status").WithHandler(() => "ok").WithDescription("Show status").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;

    using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(output);
    System.Text.Json.JsonElement endpoints = jsonDocument.RootElement.GetProperty("endpoints");
    System.Text.Json.JsonElement status = endpoints.EnumerateArray()
      .First(e => e.GetProperty("pattern").GetString()!.Contains("cap06-status"));

    status.TryGetProperty("examples", out _).ShouldBeFalse("examples property should be omitted when route has no examples");

    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability endpointCapability = capabilitiesResponse.Endpoints.First(e => e.Pattern.Contains("cap06-status"));
    endpointCapability.Examples.ShouldBeNull();
  }
}

[NuruRoute("cap06-deploy", Description = "Deploy to an environment")]
[NuruRouteExample("cap06-deploy prod", Description = "Deploy to production")]
[NuruRouteExample("cap06-deploy staging --dry-run")]
public sealed class Cap06DeployEndpoint : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<Cap06DeployEndpoint, Unit>
  {
    public ValueTask<Unit> Handle(Cap06DeployEndpoint command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

}
