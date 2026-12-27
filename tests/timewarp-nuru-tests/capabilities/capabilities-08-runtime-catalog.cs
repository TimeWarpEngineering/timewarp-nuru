#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the in-process capabilities catalog (NuruApp.CapabilitiesResponse) and the returnType descriptor.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesRuntimeCatalog
{

[TestTag("Capabilities")]
public class CapabilitiesRuntimeCatalogTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesRuntimeCatalogTests>();

  public static async Task Should_expose_catalog_after_build_without_run()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithName("rtc-tool")
      .WithDescription("Runtime catalog tool")
      .Map("rtc-only {name}").WithHandler((string name) => name).WithDescription("Only route").AsQuery().Done()
      .Build();

    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;

    catalogCapabilitiesResponse.Name.ShouldBe("rtc-tool");
    catalogCapabilitiesResponse.Description.ShouldBe("Runtime catalog tool");
    catalogCapabilitiesResponse.Filter.ShouldBeNull();
    catalogCapabilitiesResponse.Invocation.ShouldBe(InvocationCapability.StandardInvocationCapability);
    catalogCapabilitiesResponse.Endpoints.Count.ShouldBe(1);
    catalogCapabilitiesResponse.Endpoints[0].Pattern.ShouldBe("rtc-only {name}");
    catalogCapabilitiesResponse.Endpoints[0].Description.ShouldBe("Only route");
    catalogCapabilitiesResponse.Endpoints[0].Kind.ShouldBe(EndpointKind.Query);
    catalogCapabilitiesResponse.Endpoints[0].Parameters.Count.ShouldBe(1);
    catalogCapabilitiesResponse.Endpoints[0].Parameters[0].Name.ShouldBe("name");

    await Task.CompletedTask;
  }

  public static async Task Should_expose_catalog_when_build_is_called_on_the_endpoint_builder()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("rtc-endpoint-build").WithHandler(() => "x").AsQuery()
      .Build();

    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;

    catalogCapabilitiesResponse.Endpoints.Select(endpointCapability => endpointCapability.Pattern).ShouldBe(["rtc-endpoint-build"]);

    await Task.CompletedTask;
  }

  public static async Task Should_return_the_same_cached_instance()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("rtc-cached").WithHandler(() => "x").AsQuery().Done()
      .Build();

    CapabilitiesResponse firstCapabilitiesResponse = nuruApp.CapabilitiesResponse;
    CapabilitiesResponse secondCapabilitiesResponse = nuruApp.CapabilitiesResponse;

    ReferenceEquals(firstCapabilitiesResponse, secondCapabilitiesResponse).ShouldBeTrue("The unfiltered catalog is built once and cached");

    await Task.CompletedTask;
  }

  public static async Task Should_print_the_catalog_instance()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("rtc-print")
      .WithGroupPrefix("ops")
        .Map("deploy {env}").WithHandler((string env) => env).WithDescription("Deploy").AsCommand().Done()
        .Done()
      .Map("rtc-status").WithHandler(() => 1).WithExample("rtc-status", "Show status").AsQuery().Done()
      .Map("rtc-flag --verbose").WithHandler((bool verbose) => verbose ? "loud" : "quiet").AsCommand().Done()
      .Build();

    string expected = System.Text.Json.JsonSerializer.Serialize(nuruApp.CapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    int exitCode = await nuruApp.RunAsync(["--capabilities"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.TrimEnd('\r', '\n').ShouldBe(expected);
  }

  public static async Task Should_print_the_filtered_catalog()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .Map("get").WithHandler(() => "get").AsQuery().Done()
          .Done()
        .WithGroupPrefix("users")
          .Map("list").WithHandler(() => "list").AsQuery().Done()
          .Done()
        .Done()
      .Map("rtc-top").WithHandler(() => "top").AsQuery().Done()
      .Build();

    CapabilitiesResponse filteredCapabilitiesResponse = nuruApp.CapabilitiesResponse.FilterByGroup("ADMIN.config");
    string expected = System.Text.Json.JsonSerializer.Serialize(filteredCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    int exitCode = await nuruApp.RunAsync(["--capabilities", "--group-filter", "ADMIN.config"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.TrimEnd('\r', '\n').ShouldBe(expected);
    filteredCapabilitiesResponse.Filter.ShouldNotBeNull();
    filteredCapabilitiesResponse.Filter.Group.ShouldBe("ADMIN.config");
    filteredCapabilitiesResponse.Endpoints.Count.ShouldBe(1);
    filteredCapabilitiesResponse.Endpoints[0].Pattern.ShouldBe("admin config get");
    nuruApp.CapabilitiesResponse.Endpoints.Count.ShouldBe(3);
    nuruApp.CapabilitiesResponse.Filter.ShouldBeNull();
  }

  public static async Task Should_filter_by_group_like_the_cli()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "list").AsQuery().Done()
        .Map("add {title}").WithHandler((string title) => title).AsCommand().Done()
        .Done()
      .WithGroupPrefix("config")
        .Map("get").WithHandler(() => "get").AsQuery().Done()
        .Done()
      .Build();

    CapabilitiesResponse kanbanCapabilitiesResponse = nuruApp.CapabilitiesResponse.FilterByGroup("kanban");
    CapabilitiesResponse noneCapabilitiesResponse = nuruApp.CapabilitiesResponse.FilterByGroup("missing");
    CapabilitiesResponse tooDeepCapabilitiesResponse = nuruApp.CapabilitiesResponse.FilterByGroup("kanban.list");

    kanbanCapabilitiesResponse.Endpoints.Select(endpointCapability => endpointCapability.Pattern).ShouldBe(["kanban list", "kanban add {title}"]);
    noneCapabilitiesResponse.Endpoints.Count.ShouldBe(0);
    noneCapabilitiesResponse.Filter!.Group.ShouldBe("missing");
    tooDeepCapabilitiesResponse.Endpoints.Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_describe_delegate_return_types()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("rt-void").WithHandler(() => { }).AsCommand().Done()
      .Map("rt-task").WithHandler(async () => await Task.CompletedTask).AsCommand().Done()
      .Map("rt-string").WithHandler(() => "text").AsQuery().Done()
      .Map("rt-int").WithHandler(() => 42).AsQuery().Done()
      .Map("rt-task-int").WithHandler(async () => { await Task.CompletedTask; return 7; }).AsQuery().Done()
      .Map("rt-date").WithHandler(() => new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc)).AsQuery().Done()
      .Map("rt-array").WithHandler(() => Enumerable.Range(1, 2).ToArray()).AsQuery().Done()
      .Build();

    Dictionary<string, ReturnTypeCapability> returnTypes = nuruApp.CapabilitiesResponse.Endpoints
      .ToDictionary(endpointCapability => endpointCapability.Pattern, endpointCapability => endpointCapability.ReturnType!);

    AssertReturnType(returnTypes["rt-void"], "void", ReturnTypeKind.Unit);
    AssertReturnType(returnTypes["rt-task"], "void", ReturnTypeKind.Unit);
    AssertReturnType(returnTypes["rt-string"], "string", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-int"], "int", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-task-int"], "int", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-date"], "System.DateTime", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-array"], "int[]", ReturnTypeKind.Json);

    await Task.CompletedTask;
  }

  public static async Task Should_describe_endpoint_return_types()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map<RtTextQuery>()
      .Map<RtUnitCommand>()
      .Map<RtReportQuery>()
      .Build();

    Dictionary<string, ReturnTypeCapability> returnTypes = nuruApp.CapabilitiesResponse.Endpoints
      .ToDictionary(endpointCapability => endpointCapability.Pattern, endpointCapability => endpointCapability.ReturnType!);

    AssertReturnType(returnTypes["rt-endpoint-text"], "string", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-endpoint-unit"], "TimeWarp.Mediator.Unit", ReturnTypeKind.Unit);
    AssertReturnType(returnTypes["rt-endpoint-report"], "TimeWarp.Nuru.Tests.Core.CapabilitiesRuntimeCatalog.RtReport", ReturnTypeKind.Json);

    await Task.CompletedTask;
  }

  public static async Task Should_describe_problem_pair_endpoints_by_their_success_type()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map<RtProblemTextQuery>()
      .Map<RtProblemReportQuery>()
      .Build();

    Dictionary<string, ReturnTypeCapability> returnTypes = nuruApp.CapabilitiesResponse.Endpoints
      .ToDictionary(endpointCapability => endpointCapability.Pattern, endpointCapability => endpointCapability.ReturnType!);

    AssertReturnType(returnTypes["rt-problem-text"], "string", ReturnTypeKind.Primitive);
    AssertReturnType(returnTypes["rt-problem-report"], "TimeWarp.Nuru.Tests.Core.CapabilitiesRuntimeCatalog.RtReport", ReturnTypeKind.Json);

    await Task.CompletedTask;
  }

  public static async Task Should_append_literal_words_after_return_type_in_camel_case()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("rt-json-shape").WithHandler(() => "x").AsQuery().Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(testTerminal.Output);
    System.Text.Json.JsonElement endpoint = jsonDocument.RootElement.GetProperty("endpoints")[0];
    System.Text.Json.JsonProperty[] properties = [.. endpoint.EnumerateObject()];
    properties[^2].Name.ShouldBe("returnType");
    properties[^2].Value.GetProperty("name").GetString().ShouldBe("string");
    properties[^2].Value.GetProperty("kind").GetString().ShouldBe("primitive");
    properties[^1].Name.ShouldBe("literalWords");
    properties[^1].Value.EnumerateArray().Single().GetString().ShouldBe("rt-json-shape");
  }

  public static async Task Should_roundtrip_return_type_and_tolerate_its_absence()
  {
    const string LegacyJson = """
      {
        "name": "old-tool",
        "version": "1.0.0",
        "endpoints": [
          { "pattern": "ping", "groupPath": [], "kind": "query", "parameters": [], "options": [] }
        ]
      }
      """;
    CapabilitiesResponse currentCapabilitiesResponse = new()
    {
      Name = "new-tool",
      Version = "2.0.0",
      Endpoints =
      [
        new EndpointCapability
        {
          Pattern = "ping",
          LiteralWords = ["ping"],
          GroupPath = [],
          Kind = EndpointKind.Query,
          Parameters = [],
          Options = [],
          ReturnType = new ReturnTypeCapability { Name = "MyApp.Pong", Kind = ReturnTypeKind.Json }
        }
      ]
    };

    CapabilitiesResponse? legacyCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(LegacyJson, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    string json = System.Text.Json.JsonSerializer.Serialize(currentCapabilitiesResponse, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    CapabilitiesResponse? roundtrippedCapabilitiesResponse = System.Text.Json.JsonSerializer.Deserialize(json, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    legacyCapabilitiesResponse.ShouldNotBeNull();
    legacyCapabilitiesResponse.Endpoints[0].ReturnType.ShouldBeNull();
    legacyCapabilitiesResponse.Endpoints[0].LiteralWords.ShouldBeNull();
    json.ShouldContain("\"kind\": \"json\"");
    roundtrippedCapabilitiesResponse.ShouldNotBeNull();
    roundtrippedCapabilitiesResponse.Endpoints[0].LiteralWords.ShouldBe(["ping"]);
    roundtrippedCapabilitiesResponse.Endpoints[0].ReturnType.ShouldNotBeNull();
    roundtrippedCapabilitiesResponse.Endpoints[0].ReturnType!.Name.ShouldBe("MyApp.Pong");
    roundtrippedCapabilitiesResponse.Endpoints[0].ReturnType!.Kind.ShouldBe(ReturnTypeKind.Json);

    await Task.CompletedTask;
  }

  public static async Task Should_throw_when_no_catalog_is_attached()
  {
    NuruApp nuruApp = new();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => nuruApp.CapabilitiesResponse);

    invalidOperationException.Message.ShouldContain("No generated capabilities catalog");

    await Task.CompletedTask;
  }

  private static void AssertReturnType(ReturnTypeCapability returnTypeCapability, string name, ReturnTypeKind returnTypeKind)
  {
    returnTypeCapability.ShouldNotBeNull();
    returnTypeCapability.Name.ShouldBe(name);
    returnTypeCapability.Kind.ShouldBe(returnTypeKind);
  }
}

public sealed record RtReport(string Title, int Count);

[NuruRoute("rt-endpoint-text", Description = "Text query")]
public sealed class RtTextQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<RtTextQuery, string>
  {
    public ValueTask<string> Handle(RtTextQuery query, CancellationToken cancellationToken) => ValueTask.FromResult("text");
  }
}

[NuruRoute("rt-endpoint-unit", Description = "Unit command")]
public sealed class RtUnitCommand : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<RtUnitCommand, Unit>
  {
    public ValueTask<Unit> Handle(RtUnitCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("rt-endpoint-report", Description = "Report query")]
public sealed class RtReportQuery : IQuery<RtReport>
{
  public sealed class Handler : IRequestHandler<RtReportQuery, RtReport>
  {
    public ValueTask<RtReport> Handle(RtReportQuery query, CancellationToken cancellationToken) => ValueTask.FromResult(new RtReport("r", 2));
  }
}

[NuruRoute("rt-problem-text", Description = "Problem pair with a text success")]
public sealed class RtProblemTextQuery : IQuery<OneOf.OneOf<string, TimeWarp.Foundation.Types.SharedProblemDetails>>
{
  public sealed class Handler : IRequestHandler<RtProblemTextQuery, OneOf.OneOf<string, TimeWarp.Foundation.Types.SharedProblemDetails>>
  {
    public ValueTask<OneOf.OneOf<string, TimeWarp.Foundation.Types.SharedProblemDetails>> Handle(RtProblemTextQuery query, CancellationToken cancellationToken)
    {
      OneOf.OneOf<string, TimeWarp.Foundation.Types.SharedProblemDetails> ok = "text";
      return ValueTask.FromResult(ok);
    }
  }
}

[NuruRoute("rt-problem-report", Description = "Problem pair with a record success")]
public sealed class RtProblemReportQuery : IQuery<OneOf.OneOf<RtReport, TimeWarp.Foundation.Types.SharedProblemDetails>>
{
  public sealed class Handler : IRequestHandler<RtProblemReportQuery, OneOf.OneOf<RtReport, TimeWarp.Foundation.Types.SharedProblemDetails>>
  {
    public ValueTask<OneOf.OneOf<RtReport, TimeWarp.Foundation.Types.SharedProblemDetails>> Handle(RtProblemReportQuery query, CancellationToken cancellationToken)
    {
      OneOf.OneOf<RtReport, TimeWarp.Foundation.Types.SharedProblemDetails> ok = new RtReport("r", 1);
      return ValueTask.FromResult(ok);
    }
  }
}

}
