#!/usr/bin/env -S dotnet --

#region Purpose
// Pins enum element types in repeated options (--env Dev --env Staging) and the invalid-value messages.
#endregion

#region Design
// Repeated options always materialize as an array, empty when the option is omitted.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
[TestTag("Enum")]
public class EnumRepeatedOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EnumRepeatedOptionTests>();

  public enum Environment
  {
    Dev,
    Staging,
    Prod
  }

  public static async Task Should_bind_enum_array_repeated_option_multiple_values()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Dev", "--env", "Staging", "--env", "Prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Dev,Staging,Prod]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_array_repeated_option_single_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Staging"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Staging]").ShouldBeTrue();
    terminal.OutputContains("len:1").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_array_repeated_option_empty()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[]").ShouldBeTrue();
    terminal.OutputContains("len:0").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_array_case_insensitive()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "prod", "--env", "DEV"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Prod,Dev]").ShouldBeTrue();
  }

  public static async Task Should_show_error_and_valid_values_for_invalid_enum_in_array()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "invalid"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Error").ShouldBeTrue();
    terminal.ErrorContains("invalid").ShouldBeTrue();
    terminal.ErrorContains("Dev").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Staging").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Prod").ShouldBeTrue("Should show valid values");
  }

  public static async Task Should_show_error_when_invalid_value_among_valid_enums()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Dev", "--env", "nope", "--env", "Prod"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Error").ShouldBeTrue();
    terminal.ErrorContains("nope").ShouldBeTrue();
    terminal.ErrorContains("Dev").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Staging").ShouldBeTrue("Should show valid values");
    terminal.ErrorContains("Prod").ShouldBeTrue("Should show valid values");
  }

  public static async Task Should_bind_enum_array_with_short_alias()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env,-e {e}*")
        .WithHandler((Environment[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Dev", "-e", "Staging", "--env", "Prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Dev,Staging,Prod]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();
  }

  public static async Task Should_bind_ienumerable_enum_repeated_option()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((IEnumerable<Environment> e) => $"e:[{string.Join(",", e)}]|len:{e.Count()}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Dev", "--env", "Prod"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Dev,Prod]").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();
  }

  public static async Task Should_bind_nullable_enum_array_repeated_option()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[]? e) => $"e:[{string.Join(",", e ?? [])}]|null:{e is null}|len:{(e?.Length ?? -1)}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--env", "Staging"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Staging]").ShouldBeTrue();
    terminal.OutputContains("null:False").ShouldBeTrue();
    terminal.OutputContains("len:1").ShouldBeTrue();
  }

  public static async Task Should_bind_nullable_enum_array_when_empty()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}*")
        .WithHandler((Environment[]? e) => $"e:[{string.Join(",", e ?? [])}]|null:{e is null}|len:{(e?.Length ?? -1)}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[]").ShouldBeTrue();
    terminal.OutputContains("null:False").ShouldBeTrue();
    terminal.OutputContains("len:0").ShouldBeTrue();
  }

  public static async Task Should_bind_enum_array_with_mixed_options()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {e}* --tag {t} --verbose")
        .WithHandler((Environment[] e, string t, bool verbose) =>
          $"e:[{string.Join(",", e)}]|t:{t}|verbose:{verbose}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await app.RunAsync(
    [
      "deploy",
      "--env", "Dev",
      "--tag", "v1",
      "--env", "Staging",
      "--verbose"
    ]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("e:[Dev,Staging]").ShouldBeTrue();
    terminal.OutputContains("t:v1").ShouldBeTrue();
    terminal.OutputContains("verbose:True").ShouldBeTrue();
  }
}

}
