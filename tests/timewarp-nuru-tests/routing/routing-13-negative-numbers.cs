#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that negative numbers bind as values rather than being read as options.
#endregion

#region Design
// Negative numbers bind as values. Dash-prefixed text is an unknown option; after the -- separator it binds as
// a value.
// Undefined options fail the call and name the option; the handler does not run.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class NegativeNumberTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<NegativeNumberTests>();

  public static async Task Should_accept_negative_integer_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("add {x:int} {y:int}").WithHandler((int x, int y) => $"x:{x}|y:{y}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["add", "5", "-3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("x:5|y:-3").ShouldBeTrue();
  }

  public static async Task Should_accept_negative_double_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("multiply {x:double} {y:double}").WithHandler((double x, double y) => $"x:{x}|y:{y}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["multiply", "2.5", "-3.14"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("x:2.5|y:-3.14").ShouldBeTrue();
  }

  public static async Task Should_accept_multiple_negative_parameters()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("calc {a:int} {b:int} {c:int}").WithHandler((int a, int b, int c) => $"a:{a}|b:{b}|c:{c}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["calc", "-1", "2", "-3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("a:-1|b:2|c:-3").ShouldBeTrue();
  }

  public static async Task Should_accept_negative_number_alongside_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test {value:int} --flag").WithHandler((int value, bool flag) => $"value:{value}|flag:{flag}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "-5", "--flag"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:-5|flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_negative_decimal_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("price {amount:decimal}").WithHandler((decimal amount) => $"amount:{amount}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["price", "-42.99"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("amount:-42.99").ShouldBeTrue();
  }

  public static async Task Should_reject_dash_prefixed_text_as_unknown_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {text}").WithHandler((string text) => $"text:{text}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["echo", "-sometext"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '-sometext'").ShouldBeTrue();
    testTerminal.OutputContains("text:").ShouldBeFalse();
  }

  public static async Task Should_accept_dash_prefixed_text_after_separator()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {text}").WithHandler((string text) => $"text:{text}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["echo", "--", "-sometext"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("text:-sometext").ShouldBeTrue();
  }

  public static async Task Should_still_match_defined_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --verbose").WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();
  }

  public static async Task Should_reject_undefined_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --verbose").WithHandler((bool verbose) => $"verbose:{verbose}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--other"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--other'").ShouldBeTrue();
    testTerminal.OutputContains("verbose:").ShouldBeFalse();
  }

  public static async Task Should_accept_scientific_notation_negative()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("calc {value:double}").WithHandler((double value) => $"value:{value}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["calc", "-1.5e10"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:-15000000000").ShouldBeTrue();
  }

  public static async Task Should_accept_negative_number_as_option_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("calc --amount {amount:int}").WithHandler((int amount) => $"amount:{amount}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["calc", "--amount", "-5"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("amount:-5").ShouldBeTrue();
  }
}

}
