#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that enums declared inside a class produce the same allowedValues as namespace-level enums in
// app.CapabilitiesResponse, --capabilities, and generated completion (task 508-009).
// The app is built in a helper, so runs go through ExecuteAsync because RunAsync is intercepted per call
// site.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesNestedEnum
{

[TestTag("Capabilities")]
public class CapabilitiesNestedEnumTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesNestedEnumTests>();

  private static NuruApp CreateApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ne-deploy {target:NeTarget} --tier {tier}")
        .WithHandler((NeOuter.NeTarget target, NeOuter.NeInner.NeTier tier) => $"{target}:{tier}")
        .AsCommand().Done()
      .Map("ne-maybe {target:NeTarget?}")
        .WithHandler((NeOuter.NeTarget? target) => target?.ToString() ?? "none")
        .AsQuery().Done()
      .Map("ne-mode {mode:NeMode}")
        .WithHandler((NeGeneric<int>.NeMode mode) => mode.ToString())
        .AsQuery().Done()
      .Map<NeEndpointCommand>()
      .EnableCompletion()
      .Build();
    return nuruApp;
  }

  public static async Task Should_include_allowed_values_for_nested_enum_parameter_and_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    EndpointCapability deployEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(e => e.Pattern.StartsWith("ne-deploy", StringComparison.Ordinal));

    deployEndpointCapability.Parameters.Single(p => p.Name == "target").AllowedValues.ShouldBe(["Alpha", "Beta"]);
    deployEndpointCapability.Options.Single(o => o.Name == "tier").AllowedValues.ShouldBe(["Free", "Pro", "Enterprise"]);

    await Task.CompletedTask;
  }

  public static async Task Should_keep_allowed_values_for_nullable_nested_enum()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    EndpointCapability maybeEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(e => e.Pattern.StartsWith("ne-maybe", StringComparison.Ordinal));

    ParameterCapability targetParameterCapability = maybeEndpointCapability.Parameters.Single(p => p.Name == "target");
    targetParameterCapability.AllowedValues.ShouldBe(["Alpha", "Beta"]);
    targetParameterCapability.Type.ShouldBe("NeTarget?");
    targetParameterCapability.Required.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_include_allowed_values_for_enum_nested_in_generic_type()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    EndpointCapability modeEndpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(e => e.Pattern.StartsWith("ne-mode", StringComparison.Ordinal));

    modeEndpointCapability.Parameters.Single().AllowedValues.ShouldBe(["Fast", "Safe"]);

    await Task.CompletedTask;
  }

  public static async Task Should_include_allowed_values_for_nested_enum_endpoint_properties()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    EndpointCapability endpointCapability = nuruApp.CapabilitiesResponse.Endpoints.Single(e => e.Pattern.StartsWith("ne-endpoint", StringComparison.Ordinal));

    endpointCapability.Options.Single(o => o.Name == "target").AllowedValues.ShouldBe(["Alpha", "Beta"]);
    endpointCapability.Options.Single(o => o.Name == "tier").AllowedValues.ShouldBe(["Free", "Pro", "Enterprise"]);

    await Task.CompletedTask;
  }

  public static async Task Should_include_nested_enum_allowed_values_in_capabilities_output()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    await nuruApp.ExecuteAsync(["--capabilities"]);

    CapabilitiesResponse? capabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(testTerminal.AllOutput, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    capabilitiesResponse.ShouldNotBeNull();
    EndpointCapability deployEndpointCapability = capabilitiesResponse.Endpoints.Single(e => e.Pattern.StartsWith("ne-deploy", StringComparison.Ordinal));
    deployEndpointCapability.Parameters.Single(p => p.Name == "target").AllowedValues.ShouldBe(["Alpha", "Beta"]);
    deployEndpointCapability.Options.Single(o => o.Name == "tier").AllowedValues.ShouldBe(["Free", "Pro", "Enterprise"]);
  }

  public static async Task Should_run_with_nested_enum_values()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    int exitCode = await nuruApp.ExecuteAsync(["ne-deploy", "Beta", "--tier", "Pro"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Beta:Pro").ShouldBeTrue();
  }

  public static async Task Should_complete_nested_enum_parameter_values()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal);

    int exitCode = await nuruApp.ExecuteAsync(["__complete", "2", "app", "ne-deploy"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Alpha").ShouldBeTrue();
    testTerminal.OutputContains("Beta").ShouldBeTrue();
  }
}

public static class NeOuter
{
  public enum NeTarget
  {
    Alpha,
    Beta
  }

  public static class NeInner
  {
    public enum NeTier
    {
      Free,
      Pro,
      Enterprise
    }
  }
}

#pragma warning disable CA1724 // Test-only nested generic container.
public static class NeGeneric<T>
{
  public enum NeMode
  {
    Fast,
    Safe
  }
}
#pragma warning restore CA1724

[NuruRoute("ne-endpoint", Description = "Nested enum endpoint")]
public sealed class NeEndpointCommand : ICommand<Unit>
{
  [Option("target", Description = "Target")]
  public NeOuter.NeTarget NeTarget { get; set; }

  [Option("tier", Description = "Tier")]
  public NeOuter.NeInner.NeTier? NeTier { get; set; }

  public sealed class Handler : IRequestHandler<NeEndpointCommand, Unit>
  {
    public ValueTask<Unit> Handle(NeEndpointCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      _ = cancellationToken;
      return Unit.ValueTask;
    }
  }
}

}
