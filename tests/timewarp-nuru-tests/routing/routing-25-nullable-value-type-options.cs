#!/usr/bin/env -S dotnet --

#region Purpose
// Pins nullable value-type option parameters in routes and their absent-value behavior.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

#pragma warning disable RCS1163 // Unused parameter - expected in negative test cases

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class NullableValueTypeOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<NullableValueTypeOptionTests>();

  public static async Task Should_parse_nullable_long_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --id {id:long?}")
      .WithHandler((long? id) => $"id:{id}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--id", "123"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("id:123").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_int_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --count {count:int?}")
      .WithHandler((int? count) => $"count:{count}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--count", "42"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("count:42").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_nullable_long_option_without_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --id? {id:long?}")
      .WithHandler((long? id) => $"id:{id?.ToString(CultureInfo.InvariantCulture) ?? "null"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("id:null").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_error_on_invalid_nullable_long_option_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --id {id:long?}")
      .WithHandler((long? id) => $"id:{id}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--id", "notanumber"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_double_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --rate {rate:double?}")
      .WithHandler((double? rate) => $"rate:{rate}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--rate", "3.14"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("rate:3.14").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_bool_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --flag {flag:bool?}")
      .WithHandler((bool? flag) => $"flag:{flag}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--flag", "true"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_nullable_bool_option_without_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --flag? {flag:bool?}")
      .WithHandler((bool? flag) => $"flag:{(flag.HasValue ? flag.Value.ToString() : "null")}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:null").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_guid_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --guid {guid:guid?}")
      .WithHandler((Guid? guid) => $"guid:{guid}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--guid", "12345678-1234-1234-1234-123456789012"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("guid:12345678-1234-1234-1234-123456789012").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_nullable_datetime_option_with_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --date {date:datetime?}")
      .WithHandler((DateTime? date) => $"date:{date:yyyy-MM-dd}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--date", "2024-01-15"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("date:2024-01-15").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_nullable_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --id? {id:long?} --count? {count:int?}")
      .WithHandler((long? id, int? count) => $"id:{id?.ToString(CultureInfo.InvariantCulture) ?? "null"}|count:{count?.ToString(CultureInfo.InvariantCulture) ?? "null"}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--id", "123"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("id:123").ShouldBeTrue();
    testTerminal.OutputContains("count:null").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
