#!/usr/bin/env -S dotnet --

#region Purpose
// Pins how operation-derived endpoints bind scalar members and keep or replace initializers the generator cannot copy.
#endregion

#region Design
// Build() and RunAsync share a field: intercept sites come from Build()'s method or later calls on it.
// `= new()` is not a constant, so the catalog omits it. Omission keeps the initializer.
// Init-only members whose initializers the generator cannot copy, plus `= null!`, are covered here.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.AutoInitializers
{
using System.Numerics;
using System.Text.Json;
using TimeWarp.Contracts;

[TestTag("Auto")]
public class OperationEndpointDerivationInitializerTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OperationEndpointDerivationInitializerTests>();

  private static NuruApp NuruApp = null!;

  private static void CreateApp(TestTerminal testTerminal)
  {
    NuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T508JsonRequiredQuery>()
      .Map<T508ScalarQuery>()
      .Map<T508DefaultQuery>()
      .Map<T508UserQuery>()
      .Map<T508InitQuery>()
      .Map<T508InitManyQuery>()
      .Map<T508RequiredDefaultQuery>()
      .Map<T508CaseQuery>()
      .Build();
  }

  public static async Task Should_bind_the_wider_scalar_set()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(
    [
      "t508scalars",
      "--Narrow", "-2",
      "--Words", "4",
      "--Ticks", "8",
      "--Huge", "16",
      "--Day", "2020-01-02",
      "--Clock", "13:45",
      "--Big", "99",
      "--More", "1",
      "--More", "2"
    ]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("signed:-2|words:4|ticks:8|huge:16|day:2020-01-02|clock:13:45|big:99|more:1,2").ShouldBeTrue();
  }

  public static async Task Should_keep_decimal_float_const_bool_and_skip_unrepresentable_defaults()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int exitCode = await NuruApp.RunAsync(["t508defaults"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("price:1.5|ratio:2|const:true|items:set|delay:30|token:set").ShouldBeTrue();

    using TestTerminal jsonTestTerminal = new();
    CreateApp(jsonTestTerminal);
    int jsonCode = await NuruApp.RunAsync(["t508defaults", "--json-args", "{}"]);
    jsonCode.ShouldBe(0);
    jsonTestTerminal.OutputContains("price:1.5|ratio:2|const:true|items:set|delay:30|token:set").ShouldBeTrue();

    using TestTerminal describedTestTerminal = new();
    CreateApp(describedTestTerminal);
    int described = await NuruApp.RunAsync(["--capabilities"]);
    described.ShouldBe(0);
    JsonElement price = FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "Price");
    price.GetProperty("defaultValue").GetString().ShouldBe("1.5");
    JsonElement ratio = FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "Ratio");
    ratio.GetProperty("defaultValue").GetString().ShouldBe("2");
    JsonElement flag = FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "ConstFlag");
    flag.GetProperty("defaultValue").GetString().ShouldBe("true");
    flag.GetProperty("isFlag").GetBoolean().ShouldBeFalse();
    FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "Items").TryGetProperty("defaultValue", out _).ShouldBeFalse();
    FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "Delay").TryGetProperty("defaultValue", out _).ShouldBeFalse();
    FindOption(FindEndpoint(describedTestTerminal.Output, "t508defaults"), "Token").TryGetProperty("defaultValue", out _).ShouldBeFalse();
  }

  public static async Task Should_use_a_supplied_value_over_an_initializer_the_generator_cannot_copy()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);
    int argv = await NuruApp.RunAsync(["t508defaults", "--Delay", "00:00:05"]);
    argv.ShouldBe(0);
    testTerminal.OutputContains("delay:5|token:set").ShouldBeTrue();

    using TestTerminal jsonTestTerminal = new();
    CreateApp(jsonTestTerminal);
    int json = await NuruApp.RunAsync(["t508defaults", "--json-args", """{"Delay":"00:00:05"}"""]);
    json.ShouldBe(0);
    jsonTestTerminal.OutputContains("delay:5|token:set").ShouldBeTrue();

    using TestTerminal initTestTerminal = new();
    CreateApp(initTestTerminal);
    int init = await NuruApp.RunAsync(["t508init", "--Name", "ada", "--Extra", "5"]);
    init.ShouldBe(0);
    initTestTerminal.OutputContains("name:ada|extra:5").ShouldBeTrue();
  }

  public static async Task Should_keep_or_replace_many_init_only_initializers()
  {
    using TestTerminal omittedTestTerminal = new();
    CreateApp(omittedTestTerminal);
    (await NuruApp.RunAsync(["t508initmany"])).ShouldBe(0);
    omittedTestTerminal.OutputContains("wait:4|seed:41|token:set|label:null|note:n").ShouldBeTrue();

    using TestTerminal suppliedTestTerminal = new();
    CreateApp(suppliedTestTerminal);
    (await NuruApp.RunAsync(["t508initmany", "--Wait", "00:00:09", "--Seed", "5", "--Label", "x", "--Note", "m"])).ShouldBe(0);
    suppliedTestTerminal.OutputContains("wait:9|seed:5|token:set|label:x|note:m").ShouldBeTrue();

    using TestTerminal jsonOmittedTestTerminal = new();
    CreateApp(jsonOmittedTestTerminal);
    (await NuruApp.RunAsync(["t508initmany", "--json-args", "{}"])).ShouldBe(0);
    jsonOmittedTestTerminal.OutputContains("wait:4|seed:41|token:set|label:null|note:n").ShouldBeTrue();

    using TestTerminal jsonSuppliedTestTerminal = new();
    CreateApp(jsonSuppliedTestTerminal);
    (await NuruApp.RunAsync(["t508initmany", "--json-args", """{"Wait":"00:00:09","Seed":5,"Label":"x"}"""])).ShouldBe(0);
    jsonSuppliedTestTerminal.OutputContains("wait:9|seed:5|token:set|label:x|note:n").ShouldBeTrue();

    using TestTerminal describedTestTerminal = new();
    CreateApp(describedTestTerminal);
    (await NuruApp.RunAsync(["--capabilities"])).ShouldBe(0);
    JsonElement endpoint = FindEndpoint(describedTestTerminal.Output, "t508initmany");
    FindOption(endpoint, "Label").TryGetProperty("defaultValue", out _).ShouldBeFalse();
    FindOption(endpoint, "Seed").TryGetProperty("defaultValue", out _).ShouldBeFalse();
  }

  public static async Task Should_always_set_a_required_member_with_an_initializer_the_generator_cannot_copy()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);
    int exitCode = await NuruApp.RunAsync(
      ["t508reqdefault", "--json-args", """{"Wait":"00:00:02","Tag":"t","Body":{"Name":"ada"}}"""]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("wait:2|tag:t|body:ada").ShouldBeTrue();
  }

  public static async Task Should_bind_a_mixed_case_option_pair_with_a_non_copyable_initializer()
  {
    using TestTerminal flagTestTerminal = new();
    CreateApp(flagTestTerminal);
    (await NuruApp.RunAsync(["t508case", "--Mute"])).ShouldBe(0);
    flagTestTerminal.OutputContains("level:seed|mute:True").ShouldBeTrue();

    using TestTerminal levelTestTerminal = new();
    CreateApp(levelTestTerminal);
    (await NuruApp.RunAsync(["t508case", "--mute", "loud"])).ShouldBe(0);
    levelTestTerminal.OutputContains("level:loud|mute:False").ShouldBeTrue();

    using TestTerminal jsonTestTerminal = new();
    CreateApp(jsonTestTerminal);
    (await NuruApp.RunAsync(["t508case", "--json-args", """{"Mute":true}"""])).ShouldBe(0);
    jsonTestTerminal.OutputContains("level:seed|mute:True").ShouldBeTrue();

    using TestTerminal jsonLevelTestTerminal = new();
    CreateApp(jsonLevelTestTerminal);
    (await NuruApp.RunAsync(["t508case", "--json-args", """{"mute":"loud"}"""])).ShouldBe(0);
    jsonLevelTestTerminal.OutputContains("level:loud|mute:False").ShouldBeTrue();
  }

  public static async Task Should_construct_a_positional_record_and_a_required_init_member()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int recordExit = await NuruApp.RunAsync(["t508user", "--Id", "7"]);
    recordExit.ShouldBe(0);
    testTerminal.OutputContains("id:7").ShouldBeTrue();

    int initExit = await NuruApp.RunAsync(["t508init", "--Name", "ada"]);
    initExit.ShouldBe(0);
    testTerminal.OutputContains("name:ada|extra:3").ShouldBeTrue();
  }

  public static async Task Should_reject_argv_for_a_required_json_member()
  {
    using TestTerminal testTerminal = new();
    CreateApp(testTerminal);

    int argv = await NuruApp.RunAsync(["t508jsonreq", "--Body", "nope"]);
    argv.ShouldBe(1);
    testTerminal.ErrorContains("--Body is JSON. Pass it with --json-args.").ShouldBeTrue();

    testTerminal.Clear();
    int bare = await NuruApp.RunAsync(["t508jsonreq", "--Body", "--json-args", """{"Body":{"Name":"ada"}}"""]);
    bare.ShouldBe(1);
    testTerminal.ErrorContains("--Body is JSON. Pass it with --json-args.").ShouldBeTrue();

    int missing = await NuruApp.RunAsync(["t508jsonreq"]);
    missing.ShouldBe(1);
    testTerminal.ErrorContains("Error: pass --Body via --json-args.").ShouldBeTrue();

    int exitCode = await NuruApp.RunAsync(["t508jsonreq", "--json-args", """{"Body":{"Name":"ada"}}"""]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("body:ada").ShouldBeTrue();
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

[Operation("t508scalars")]
internal sealed class T508ScalarQuery : IQuery<string>
{
  public sbyte Narrow { get; set; }

  public ushort Words { get; set; }

  public uint Ticks { get; set; }

  public ulong Huge { get; set; }

  public DateOnly Day { get; set; }

  public TimeOnly Clock { get; set; }

  [TypeStemIdentifier("CLI option name derived from the property")]
  public BigInteger Big { get; set; }

  public ushort[] More { get; set; } = [];

  public sealed class Handler : IRequestHandler<T508ScalarQuery, string>
  {
    public ValueTask<string> Handle(T508ScalarQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult(
        $"signed:{query.Narrow.ToString(CultureInfo.InvariantCulture)}"
        + $"|words:{query.Words.ToString(CultureInfo.InvariantCulture)}"
        + $"|ticks:{query.Ticks.ToString(CultureInfo.InvariantCulture)}"
        + $"|huge:{query.Huge.ToString(CultureInfo.InvariantCulture)}"
        + $"|day:{query.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
        + $"|clock:{query.Clock.ToString("HH:mm", CultureInfo.InvariantCulture)}"
        + $"|big:{query.Big.ToString(CultureInfo.InvariantCulture)}"
        + $"|more:{string.Join(',', query.More)}");
    }
  }
}

internal sealed class T508Fresh
{
}

internal static class T508Const
{
  public const bool On = true;
}

[Operation("t508defaults")]
internal sealed class T508DefaultQuery : IQuery<string>
{
  public decimal Price { get; set; } = 1.5m;

  public float Ratio { get; set; } = 2f;

  public bool ConstFlag { get; set; } = T508Const.On;

  [TypeStemIdentifier("CLI option name derived from the property")]
  public T508Fresh? Items { get; set; } = new();

  public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(30);

  public Guid Token { get; set; } = Guid.NewGuid();

  public sealed class Handler : IRequestHandler<T508DefaultQuery, string>
  {
    public ValueTask<string> Handle(T508DefaultQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      string items = query.Items is null ? "null" : "set";
      string token = query.Token == Guid.Empty ? "empty" : "set";
      return ValueTask.FromResult(
        $"price:{query.Price.ToString(CultureInfo.InvariantCulture)}"
        + $"|ratio:{query.Ratio.ToString(CultureInfo.InvariantCulture)}"
        + $"|const:{(query.ConstFlag ? "true" : "false")}"
        + $"|items:{items}"
        + $"|delay:{query.Delay.TotalSeconds.ToString(CultureInfo.InvariantCulture)}"
        + $"|token:{token}");
    }
  }
}

internal sealed class T508Body
{
  public string Name { get; set; } = "";
}

[Operation("t508jsonreq")]
internal sealed class T508JsonRequiredQuery : IQuery<string>
{
  [TypeStemIdentifier("JSON member name of the operation body that the test sends")]
  public required T508Body Body { get; set; }

  public sealed class Handler : IRequestHandler<T508JsonRequiredQuery, string>
  {
    public ValueTask<string> Handle(T508JsonRequiredQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult("body:" + query.Body.Name);
    }
  }
}

[Operation("t508user")]
internal sealed record T508UserQuery(int Id) : IQuery<string>
{
  public sealed class Handler : IRequestHandler<T508UserQuery, string>
  {
    public ValueTask<string> Handle(T508UserQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult("id:" + query.Id.ToString(CultureInfo.InvariantCulture));
    }
  }
}

[Operation("t508init")]
internal sealed class T508InitQuery : IQuery<string>
{
  public required string Name { get; init; }

  public int Extra { get; init; } = 3;

  public sealed class Handler : IRequestHandler<T508InitQuery, string>
  {
    public ValueTask<string> Handle(T508InitQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"name:{query.Name}|extra:{query.Extra.ToString(CultureInfo.InvariantCulture)}");
    }
  }
}

internal static class T508Seed
{
  public static int Next() => 41;

  public static string Text() => "seed";
}

[Operation("t508initmany")]
internal sealed class T508InitManyQuery : IQuery<string>
{
  public TimeSpan Wait { get; init; } = TimeSpan.FromSeconds(4);

  public int Seed { get; init; } = T508Seed.Next();

  public Guid Token { get; init; } = Guid.NewGuid();

  public string Label { get; init; } = null!;

  public string Note { get; init; } = string.Concat("n", string.Empty);

  public sealed class Handler : IRequestHandler<T508InitManyQuery, string>
  {
    public ValueTask<string> Handle(T508InitManyQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      string token = query.Token == Guid.Empty ? "empty" : "set";
      return ValueTask.FromResult(
        $"wait:{query.Wait.TotalSeconds.ToString(CultureInfo.InvariantCulture)}"
        + $"|seed:{query.Seed.ToString(CultureInfo.InvariantCulture)}"
        + $"|token:{token}"
        + $"|label:{query.Label ?? "null"}"
        + $"|note:{query.Note}");
    }
  }
}

[Operation("t508reqdefault")]
internal sealed class T508RequiredDefaultQuery : IQuery<string>
{
  public required TimeSpan Wait { get; set; } = TimeSpan.FromSeconds(1);

  public required string Tag { get; init; } = null!;

  [TypeStemIdentifier("JSON member name of the operation body that the test sends")]
  public required T508Body Body { get; set; } = new();

  public sealed class Handler : IRequestHandler<T508RequiredDefaultQuery, string>
  {
    public ValueTask<string> Handle(T508RequiredDefaultQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult(
        $"wait:{query.Wait.TotalSeconds.ToString(CultureInfo.InvariantCulture)}|tag:{query.Tag}|body:{query.Body.Name}");
    }
  }
}

[Operation("t508case")]
internal sealed class T508CaseQuery : IQuery<string>
{
  [Option("mute")]
  public string Level { get; set; } = T508Seed.Text();

#pragma warning disable CA1805 // `= false` makes Mute the flag this case-option test binds
  public bool Mute { get; set; } = false;
#pragma warning restore CA1805

  public sealed class Handler : IRequestHandler<T508CaseQuery, string>
  {
    public ValueTask<string> Handle(T508CaseQuery query, CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return ValueTask.FromResult($"level:{query.Level}|mute:{query.Mute}");
    }
  }
}
}
