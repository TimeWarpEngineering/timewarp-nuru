#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that [NuruRoute] endpoints generate TryParse handling for nullable value type options (GitHub issue
// #149).
#endregion

#region Design
// Reproduces a reported bug: the source generator did not generate TryParse for nullable value type options on
// [NuruRoute] endpoints.
#endregion

#pragma warning disable CA1062 // Validate arguments of public methods

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Auto
{

[TestTag("Auto")]
public class EndpointNullableOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EndpointNullableOptionTests>();

  public static async Task Should_parse_nullable_long_option_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullLongEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nulllong", "123", "--exclude", "456"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Id:123").ShouldBeTrue();
    testTerminal.OutputContains("Exclude:456").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_omitted_nullable_long_option_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullLongEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nulllong", "123"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Id:123").ShouldBeTrue();
    testTerminal.OutputContains("Exclude:null").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_int_option_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullIntEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nullint", "--max", "100"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Max:100").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_omitted_nullable_int_option_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullIntEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nullint"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Max:null").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_error_on_invalid_nullable_long_option_value_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullLongEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nulllong", "123", "--exclude", "notanumber"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_nullable_options_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullMultiEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nullmulti", "--id", "999", "--count", "50"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Id:999").ShouldBeTrue();
    testTerminal.OutputContains("Count:50").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_partial_nullable_options_on_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<NullMultiEndpoint>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["nullmulti", "--id", "777"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Id:777").ShouldBeTrue();
    testTerminal.OutputContains("Count:null").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

[NuruRoute("nulllong", Description = "Test with nullable long option")]
public sealed class NullLongEndpoint : ICommand<Unit>
{
  [Parameter(Description = "ID parameter")]
  public long Id { get; set; }

  [Option("exclude", "e", Description = "Exclude ID")]
  public long? ExcludeId { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<NullLongEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(NullLongEndpoint command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync($"Id:{command.Id}");
      await terminal.WriteLineAsync($"Exclude:{command.ExcludeId?.ToString(CultureInfo.InvariantCulture) ?? "null"}");
      return default;
    }
  }
}

[NuruRoute("nullint", Description = "Test with nullable int option")]
public sealed class NullIntEndpoint : ICommand<Unit>
{
  [Option("max", "m", Description = "Maximum count")]
  public int? Max { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<NullIntEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(NullIntEndpoint command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync($"Max:{command.Max?.ToString(CultureInfo.InvariantCulture) ?? "null"}");
      return default;
    }
  }
}

[NuruRoute("nullmulti", Description = "Test with multiple nullable options")]
public sealed class NullMultiEndpoint : ICommand<Unit>
{
  [Option("id", "i", Description = "Optional ID")]
  public long? Id { get; set; }

  [Option("count", "c", Description = "Optional count")]
  public int? Count { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<NullMultiEndpoint, Unit>
  {
    public async ValueTask<Unit> Handle(NullMultiEndpoint command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync($"Id:{command.Id?.ToString(CultureInfo.InvariantCulture) ?? "null"}");
      await terminal.WriteLineAsync($"Count:{command.Count?.ToString(CultureInfo.InvariantCulture) ?? "null"}");
      return default;
    }
  }
}

}
