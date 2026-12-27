#!/usr/bin/env -S dotnet --

#region Purpose
// Pins how [Operation] plus a mediator kind derives a Nuru endpoint: routes, parameters, options, capabilities.
// [Operation(Group)] is the groupPath and never a route or command prefix. Build() and RunAsync share a
// field because intercept sites come from Build()'s method or later calls on it.
#endregion

#pragma warning disable CA1062 // Handlers trust the mediator request instance
#pragma warning disable CA1819 // Repeated and JSON members are arrays on purpose
#pragma warning disable CA1002 // Bag is List<T> so the capability type has a type argument
#pragma warning disable CA2227 // Derived members need a public setter
#pragma warning disable CA1805 // `= false` is the flag initializer this task derives
#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Auto
{
using System.ComponentModel;
using System.Text.Json;
using TimeWarp.Contracts;

[TestTag("Auto")]
public class OperationEndpointDerivationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OperationEndpointDerivationTests>();

  private static NuruApp NuruApp = null!;

  private static void CreateApp(TestTerminal testTerminal)
  {
    NuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T508QuoteQuery>()
      .Map<T508BoolQuery>()
      .Map<T508EnumQuery>()
      .Map<T508RepeatQuery>()
      .Map<T508JsonQuery>()
      .Map<T508GroupedAddQuery>()
      .Map<T508CliGroupQuery>()
      .Map<T508AttrQuery>()
      .Map<T508KeepDescriptionQuery>()
      .Build();
  }

  public static async Task Should_route_from_the_operation_name_and_member_options()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508quote", "--Title", "hi", "--Label", "loud", "--Count", "9"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("title:hi|label:loud|count:9").ShouldBeTrue();
  }

  public static async Task Should_keep_initializer_defaults_when_options_are_omitted()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508quote", "--Title", "hi"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("title:hi|label:plain|count:4").ShouldBeTrue();
  }

  public static async Task Should_reject_a_missing_required_member()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508quote"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
  }

  public static async Task Should_keep_a_true_bool_initializer_when_the_option_is_omitted()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508bool"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("analyzers:true|verbose:false|maybe:null").ShouldBeTrue();
  }

  public static async Task Should_accept_true_and_false_for_a_bool_initializer()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508bool", "--IncludeAnalyzers", "false", "--Verbose", "--Maybe", "true"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("analyzers:false|verbose:true|maybe:true").ShouldBeTrue();
  }

  public static async Task Should_keep_a_non_nullable_enum_initializer_and_require_one_without()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int missing = await NuruApp.RunAsync(["t508enum"]);
    missing.ShouldBe(1);

    int exitCode = await NuruApp.RunAsync(["t508enum", "--RequiredMode", "Slow"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:Fast|required:Slow").ShouldBeTrue();
  }

  public static async Task Should_parse_a_non_nullable_enum_value()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508enum", "--Mode", "Slow", "--RequiredMode", "Fast"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mode:Slow|required:Fast").ShouldBeTrue();
  }

  public static async Task Should_repeat_scalar_arrays()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(
      ["t508repeat", "--Tags", "a", "--Tags", "b", "--Numbers", "2", "--Numbers", "3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("tags:a,b|numbers:2,3").ShouldBeTrue();
  }

  public static async Task Should_reject_argv_for_a_json_member_and_accept_json_args()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int rejected = await NuruApp.RunAsync(["t508json", "--Notes", "nope"]);
    rejected.ShouldBe(1);
    testTerminal.ErrorContains("--Notes is JSON. Pass it with --json-args.").ShouldBeTrue();

    int exitCode = await NuruApp.RunAsync(
      ["t508json", "--json-args", """{"Notes":[{"Path":"a.cs","Version":2}]}"""]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("notes:a.cs:2").ShouldBeTrue();
  }

  public static async Task Should_leave_an_omitted_json_member_empty()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508json"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("notes:0").ShouldBeTrue();
  }

  public static async Task Should_take_the_group_from_a_containing_route_group()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508calc", "add", "--X", "2", "--Y", "3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("sum:5").ShouldBeTrue();
  }

  public static async Task Should_take_the_group_from_nuru_cli_binding_when_no_route_group_is_present()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508tools", "status"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("tools").ShouldBeTrue();
  }

  public static async Task Should_describe_derived_endpoints_with_the_same_capability_shape()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);

    JsonElement quote = FindEndpoint(testTerminal.Output, "t508quote");
    quote.GetProperty("kind").GetString().ShouldBe("query");
    quote.GetProperty("description").GetString().ShouldBe("Quote a title");
    JsonElement label = FindOption(quote, "Label");
    label.GetProperty("required").GetBoolean().ShouldBeFalse();
    label.GetProperty("defaultValue").GetString().ShouldBe("\"plain\"");
    label.GetProperty("description").GetString().ShouldBe("Label text");

    JsonElement title = FindOption(quote, "Title");
    title.GetProperty("required").GetBoolean().ShouldBeTrue();

    JsonElement analyzers = FindOption(FindEndpoint(testTerminal.Output, "t508bool"), "IncludeAnalyzers");
    analyzers.GetProperty("type").GetString().ShouldBe("bool");
    analyzers.GetProperty("isFlag").GetBoolean().ShouldBeFalse();
    analyzers.GetProperty("required").GetBoolean().ShouldBeFalse();
    analyzers.GetProperty("defaultValue").GetString().ShouldBe("true");

    JsonElement verbose = FindOption(FindEndpoint(testTerminal.Output, "t508bool"), "Verbose");
    verbose.GetProperty("isFlag").GetBoolean().ShouldBeTrue();
    verbose.GetProperty("defaultValue").GetString().ShouldBe("false");

    JsonElement mode = FindOption(FindEndpoint(testTerminal.Output, "t508enum"), "Mode");
    mode.GetProperty("required").GetBoolean().ShouldBeFalse();
    mode.GetProperty("allowedValues").EnumerateArray().Select(value => value.GetString()).ShouldContain("Fast");
    mode.GetProperty("allowedValues").EnumerateArray().Select(value => value.GetString()).ShouldContain("Slow");

    JsonElement requiredMode = FindOption(FindEndpoint(testTerminal.Output, "t508enum"), "RequiredMode");
    requiredMode.GetProperty("required").GetBoolean().ShouldBeTrue();

    JsonElement numbers = FindOption(FindEndpoint(testTerminal.Output, "t508repeat"), "Numbers");
    numbers.GetProperty("type").GetString().ShouldBe("int");
    numbers.GetProperty("isRepeated").GetBoolean().ShouldBeTrue();

    JsonElement notes = FindOption(FindEndpoint(testTerminal.Output, "t508json"), "Notes");
    notes.GetProperty("type").GetString()!.ShouldStartWith("json ");
    notes.GetProperty("type").GetString()!.ShouldContain("T508Note");
    notes.GetProperty("type").GetString()!.ShouldNotContain("global::");

    JsonElement bag = FindOption(FindEndpoint(testTerminal.Output, "t508json"), "Bag");
    string? bagType = bag.GetProperty("type").GetString();
    bagType.ShouldNotBeNull();
    bagType.ShouldContain("List<");
    bagType.ShouldContain("T508Note");
    bagType.ShouldNotContain("global::");

    JsonElement grouped = FindEndpoint(testTerminal.Output, "t508calc add");
    grouped.GetProperty("groupPath").EnumerateArray().Select(value => value.GetString()).ShouldBe(["t508calc"]);

    JsonElement tools = FindEndpoint(testTerminal.Output, "t508tools status");
    tools.GetProperty("groupPath").EnumerateArray().Select(value => value.GetString()).ShouldBe(["t508tools"]);

    JsonElement ungrouped = FindEndpoint(testTerminal.Output, "t508quote");
    ungrouped.GetProperty("groupPath").GetArrayLength().ShouldBe(0);

    JsonElement attributeLabel = FindOption(FindEndpoint(testTerminal.Output, "t508attr"), "label");
    ShouldMatchExceptName(label, attributeLabel);

    JsonElement quoteEndpoint = FindEndpoint(testTerminal.Output, "t508quote");
    JsonElement attributeEndpoint = FindEndpoint(testTerminal.Output, "t508attr");
    string[] derivedEndpointKeys = [.. quoteEndpoint.EnumerateObject().Select(jsonProperty => jsonProperty.Name).Order()];
    string[] attributeEndpointKeys = [.. attributeEndpoint.EnumerateObject().Select(jsonProperty => jsonProperty.Name).Order()];
    derivedEndpointKeys.ShouldBe(attributeEndpointKeys);

    JsonElement kept = FindEndpoint(testTerminal.Output, "t508keepdesc");
    kept.GetProperty("description").GetString().ShouldBe("Kept from operation");
  }

  public static async Task Should_filter_derived_groups()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["--capabilities", "--group-filter", "t508calc"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("t508calc add").ShouldBeTrue();
    testTerminal.OutputContains("t508quote").ShouldBeFalse();
    testTerminal.OutputContains("\"group\": \"t508calc\"").ShouldBeTrue();
  }

  private static void ShouldMatchExceptName(JsonElement derived, JsonElement attribute)
  {
    Dictionary<string, string> derivedValues = PropertiesExceptName(derived);
    Dictionary<string, string> attributeValues = PropertiesExceptName(attribute);
    derivedValues.Keys.Order().ShouldBe(attributeValues.Keys.Order());
    foreach (string key in derivedValues.Keys.Order())
      derivedValues[key].ShouldBe(attributeValues[key]);
  }

  private static Dictionary<string, string> PropertiesExceptName(JsonElement element)
  {
    Dictionary<string, string> values = [];
    foreach (JsonProperty jsonProperty in element.EnumerateObject())
    {
      if (jsonProperty.NameEquals("name"))
        continue;

      values[jsonProperty.Name] = jsonProperty.Value.GetRawText();
    }

    return values;
  }

  private static JsonElement FindEndpoint(string json, string pattern)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    foreach (JsonElement endpoint in jsonDocument.RootElement.GetProperty("endpoints").EnumerateArray())
    {
      if (endpoint.GetProperty("pattern").GetString() == pattern)
        return endpoint.Clone();
    }

    throw new InvalidOperationException($"Endpoint '{pattern}' was not in --capabilities.");
  }

  private static JsonElement FindOption(JsonElement endpoint, string name)
  {
    foreach (JsonElement option in endpoint.GetProperty("options").EnumerateArray())
    {
      if (option.GetProperty("name").GetString() == name)
        return option.Clone();
    }

    throw new InvalidOperationException($"Option '{name}' was not on '{endpoint.GetProperty("pattern").GetString()}'.");
  }
}

[Operation("t508quote", Description = "Quote a title")]
public sealed class T508QuoteQuery : IQuery<string>
{
  [Description("Title text")]
  public required string Title { get; set; }

  [Description("Label text")]
  public string Label { get; set; } = "plain";

  public int Count { get; set; } = 4;

  public sealed class Handler : IRequestHandler<T508QuoteQuery, string>
  {
    public ValueTask<string> Handle(T508QuoteQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"title:{query.Title}|label:{query.Label}|count:{query.Count.ToString(CultureInfo.InvariantCulture)}");
    }
  }
}

[Operation("t508bool", Description = "Bool defaults")]
public sealed class T508BoolQuery : IQuery<string>
{
  [Description("Include analyzers")]
  public bool IncludeAnalyzers { get; set; } = true;

  public bool Verbose { get; set; } = false;

  public bool? Maybe { get; set; }

  public sealed class Handler : IRequestHandler<T508BoolQuery, string>
  {
    public ValueTask<string> Handle(T508BoolQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      string maybe = query.Maybe switch { true => "true", false => "false", null => "null" };
      return ValueTask.FromResult(
        $"analyzers:{(query.IncludeAnalyzers ? "true" : "false")}|verbose:{(query.Verbose ? "true" : "false")}|maybe:{maybe}");
    }
  }
}

public enum T508Mode
{
  Fast,
  Slow
}

[Operation("t508enum")]
public sealed class T508EnumQuery : IQuery<string>
{
  [TypeStemIdentifier("CLI option name derived from the property")]
  public T508Mode Mode { get; set; } = T508Mode.Fast;

  [TypeStemIdentifier("CLI option name derived from the property")]
  public required T508Mode RequiredMode { get; set; }

  public sealed class Handler : IRequestHandler<T508EnumQuery, string>
  {
    public ValueTask<string> Handle(T508EnumQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"mode:{query.Mode}|required:{query.RequiredMode}");
    }
  }
}

[Operation("t508repeat")]
public sealed class T508RepeatQuery : IQuery<string>
{
  public string[] Tags { get; set; } = [];

  public int[] Numbers { get; set; } = [];

  public sealed class Handler : IRequestHandler<T508RepeatQuery, string>
  {
    public ValueTask<string> Handle(T508RepeatQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"tags:{string.Join(',', query.Tags)}|numbers:{string.Join(',', query.Numbers)}");
    }
  }
}

public sealed class T508Note
{
  public string Path { get; set; } = "";

  public int Version { get; set; }
}

[Operation("t508json")]
public sealed class T508JsonQuery : IQuery<string>
{
  public T508Note[] Notes { get; set; } = [];

  public List<T508Note> Bag { get; set; } = [];

  public sealed class Handler : IRequestHandler<T508JsonQuery, string>
  {
    public ValueTask<string> Handle(T508JsonQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      if (query.Notes is null || query.Notes.Length == 0)
        return ValueTask.FromResult("notes:0");

      T508Note firstT508Note = query.Notes[0];
      return ValueTask.FromResult($"notes:{firstT508Note.Path}:{firstT508Note.Version.ToString(CultureInfo.InvariantCulture)}");
    }
  }
}

[NuruRouteGroup("t508calc")]
public abstract class T508CalcGroup;

[Operation("add", Description = "Add two numbers")]
public sealed class T508GroupedAddQuery : T508CalcGroup, IQuery<string>
{
  public int X { get; set; }

  public int Y { get; set; }

  public sealed class Handler : IRequestHandler<T508GroupedAddQuery, string>
  {
    public ValueTask<string> Handle(T508GroupedAddQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"sum:{(query.X + query.Y).ToString(CultureInfo.InvariantCulture)}");
    }
  }
}

[Operation("status")]
[NuruCliBinding(Group = "t508tools")]
public sealed class T508CliGroupQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<T508CliGroupQuery, string>
  {
    public ValueTask<string> Handle(T508CliGroupQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      return ValueTask.FromResult("tools");
    }
  }
}

[NuruRoute("t508attr", Description = "Attribute option")]
public sealed class T508AttrQuery : IQuery<string>
{
  [Option("label", Description = "Label text")]
  public string Label { get; set; } = "plain";

  public sealed class Handler : IRequestHandler<T508AttrQuery, string>
  {
    public ValueTask<string> Handle(T508AttrQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult(query.Label);
    }
  }
}

[NuruRoute("t508keepdesc")]
[Operation("t508wiped", Description = "Kept from operation")]
public sealed class T508KeepDescriptionQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<T508KeepDescriptionQuery, string>
  {
    public ValueTask<string> Handle(T508KeepDescriptionQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      return ValueTask.FromResult("kept");
    }
  }
}
}
