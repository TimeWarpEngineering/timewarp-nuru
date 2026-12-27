#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that CapabilitiesResponse survives a serialize then deserialize roundtrip.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesRoundtrip
{

public enum DeployEnvironment { Development, Staging, Production }

[TestTag("Capabilities")]
public class CapabilitiesRoundtripTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesRoundtripTests>();

  public static async Task Should_roundtrip_capabilities_response()
  {
    CapabilitiesResponse originalCapabilitiesResponse = new()
    {
      Name = "mytool",
      Version = "1.2.3",
      Description = "A test tool",
      Endpoints =
      [
        new EndpointCapability
        {
          Pattern = "deploy {env}",
          GroupPath = ["ops"],
          Aliases = ["dep"],
          Description = "Deploy to environment",
          Kind = EndpointKind.Command,
          Parameters =
          [
            new ParameterCapability
            {
              Name = "env",
              Type = "string",
              Required = true,
              IsCatchAll = false
            }
          ],
          Options = []
        }
      ]
    };

    string json = System.Text.Json.JsonSerializer.Serialize(originalCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    CapabilitiesResponse? roundtrippedCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    roundtrippedCapabilitiesResponse.ShouldNotBeNull();
    roundtrippedCapabilitiesResponse.Name.ShouldBe("mytool");
    roundtrippedCapabilitiesResponse.Version.ShouldBe("1.2.3");
    roundtrippedCapabilitiesResponse.Description.ShouldBe("A test tool");
    roundtrippedCapabilitiesResponse.Endpoints.Count.ShouldBe(1);

    EndpointCapability endpointCapability = roundtrippedCapabilitiesResponse.Endpoints[0];
    endpointCapability.Pattern.ShouldBe("deploy {env}");
    endpointCapability.GroupPath.ShouldBe(["ops"]);
    endpointCapability.Aliases.ShouldBe(["dep"]);
    endpointCapability.Kind.ShouldBe(EndpointKind.Command);
    endpointCapability.Parameters.Count.ShouldBe(1);
    endpointCapability.Options.Count.ShouldBe(0);

    ParameterCapability parameterCapability = endpointCapability.Parameters[0];
    parameterCapability.Name.ShouldBe("env");
    parameterCapability.Type.ShouldBe("string");
    parameterCapability.Required.ShouldBeTrue();
    parameterCapability.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_roundtrip_all_endpoint_kinds()
  {
    EndpointKind[] kinds = [EndpointKind.Query, EndpointKind.Command, EndpointKind.IdempotentCommand, EndpointKind.Unspecified];

    foreach (EndpointKind endpointKind in kinds)
    {
      CapabilitiesResponse originalCapabilitiesResponse = new()
      {
        Name = "tool",
        Version = "1.0.0",
        Endpoints =
        [
          new EndpointCapability
          {
            Pattern = "cmd",
            GroupPath = [],
            Kind = endpointKind,
            Parameters = [],
            Options = []
          }
        ]
      };

      string json = System.Text.Json.JsonSerializer.Serialize(originalCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
      CapabilitiesResponse? roundtrippedCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

      roundtrippedCapabilitiesResponse.ShouldNotBeNull();
      roundtrippedCapabilitiesResponse.Endpoints[0].Kind.ShouldBe(endpointKind, $"Kind {endpointKind} should roundtrip correctly");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_parse_capabilities_output_as_valid_json()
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
    invocation.EnumerateObject().Count().ShouldBe(5);
    invocation.GetProperty("jsonArgs").GetString().ShouldBe("--json-args");
    invocation.GetProperty("stdin").GetString().ShouldBe("-");
    invocation.GetProperty("filePrefix").GetString().ShouldBe("@");
    invocation.GetProperty("merge").GetString().ShouldBe("argvOverridesJson");
    invocation.GetProperty("unknownKeys").GetString().ShouldBe("error");

    await Task.CompletedTask;
  }

  public static async Task Should_deserialize_capabilities_output_to_dto()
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

    await Task.CompletedTask;
  }

  public static async Task Should_include_allowed_values_for_enum_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {deployEnvironment}").WithHandler((DeployEnvironment deployEnvironment) => $"Deploying to {deployEnvironment}").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability deployEndpointCapability = capabilitiesResponse.Endpoints.First(endpointCapability => endpointCapability.Pattern.Contains("deploy"));
    deployEndpointCapability.Options.Count.ShouldBe(1);

    OptionCapability envOptionCapability = deployEndpointCapability.Options[0];
    envOptionCapability.AllowedValues.ShouldNotBeNull("Enum option should have AllowedValues");
    envOptionCapability.AllowedValues!.ShouldContain("Development");
    envOptionCapability.AllowedValues!.ShouldContain("Staging");
    envOptionCapability.AllowedValues!.ShouldContain("Production");

    await Task.CompletedTask;
  }

  public static async Task Should_not_include_allowed_values_for_string_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}").WithHandler((string name) => $"Hello {name}").Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;
    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(output, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability greetEndpointCapability = capabilitiesResponse.Endpoints.First(endpointCapability => endpointCapability.Pattern.Contains("greet"));
    greetEndpointCapability.Parameters[0].AllowedValues.ShouldBeNull("String parameter should not have AllowedValues");

    await Task.CompletedTask;
  }

  public static async Task Should_roundtrip_invocation()
  {
    CapabilitiesResponse originalCapabilitiesResponse = new()
    {
      Name = "mytool",
      Version = "1.0.0",
      Endpoints = [],
      Invocation = InvocationCapability.StandardInvocationCapability
    };

    string json = System.Text.Json.JsonSerializer.Serialize(originalCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    CapabilitiesResponse? roundtrippedCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    roundtrippedCapabilitiesResponse.ShouldNotBeNull();
    AssertStandardInvocation(roundtrippedCapabilitiesResponse.Invocation);

    await Task.CompletedTask;
  }

  public static async Task Should_load_capabilities_document_that_omits_invocation()
  {
    string json =
      """
      {
        "name": "oldtool",
        "version": "0.1.0",
        "endpoints": []
      }
      """;

    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    capabilitiesResponse.Name.ShouldBe("oldtool");
    capabilitiesResponse.Version.ShouldBe("0.1.0");
    capabilitiesResponse.Endpoints.Count.ShouldBe(0);
    capabilitiesResponse.Invocation.ShouldBeNull();

    await Task.CompletedTask;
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
