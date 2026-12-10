#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that generated route binding parses numbers and dates with invariant culture.
#endregion

#region Design
// Parsing runs under de-DE. InvariantCulture treats the comma as a thousands separator, so "3,14" parses as
// 314.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
[TestTag("TypeConversion")]
public class InvariantCultureBindingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InvariantCultureBindingTests>();

  public static async Task Should_parse_double_3_14_under_de_de_culture()
  {
    CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
    CultureInfo originalUiCultureInfo = CultureInfo.CurrentUICulture;
    CultureInfo.CurrentCulture = new CultureInfo("de-DE");
    CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("calc {value:double}")
          .WithHandler((double value) => $"value:{value.ToString(CultureInfo.InvariantCulture)}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["calc", "3.14"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("value:3.14").ShouldBeTrue();
    }
    finally
    {
      CultureInfo.CurrentCulture = originalCultureInfo;
      CultureInfo.CurrentUICulture = originalUiCultureInfo;
    }
  }

  public static async Task Should_parse_comma_as_thousands_separator_under_de_de_culture()
  {
    CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
    CultureInfo originalUiCultureInfo = CultureInfo.CurrentUICulture;
    CultureInfo.CurrentCulture = new CultureInfo("de-DE");
    CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("calc {value:double}")
          .WithHandler((double value) => $"value:{value.ToString(CultureInfo.InvariantCulture)}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["calc", "3,14"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("value:314").ShouldBeTrue();
    }
    finally
    {
      CultureInfo.CurrentCulture = originalCultureInfo;
      CultureInfo.CurrentUICulture = originalUiCultureInfo;
    }
  }

  public static async Task Should_parse_decimal_under_de_de_culture()
  {
    CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
    CultureInfo originalUiCultureInfo = CultureInfo.CurrentUICulture;
    CultureInfo.CurrentCulture = new CultureInfo("de-DE");
    CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("price {value:decimal}")
          .WithHandler((decimal value) => $"price:{value.ToString(CultureInfo.InvariantCulture)}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["price", "19.99"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("price:19.99").ShouldBeTrue();
    }
    finally
    {
      CultureInfo.CurrentCulture = originalCultureInfo;
      CultureInfo.CurrentUICulture = originalUiCultureInfo;
    }
  }

  public static async Task Should_parse_datetime_iso8601_under_de_de_culture()
  {
    CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
    CultureInfo originalUiCultureInfo = CultureInfo.CurrentUICulture;
    CultureInfo.CurrentCulture = new CultureInfo("de-DE");
    CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("date {value:DateTime}")
          .WithHandler((DateTime value) => $"date:{value:yyyy-MM-dd}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["date", "2024-01-15"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("date:2024-01-15").ShouldBeTrue();
    }
    finally
    {
      CultureInfo.CurrentCulture = originalCultureInfo;
      CultureInfo.CurrentUICulture = originalUiCultureInfo;
    }
  }

  public static async Task Should_accept_bool_yes_as_true()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "yes"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_no_as_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "no"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:False").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_1_as_true()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "1"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_0_as_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "0"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:False").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_on_as_true()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "on"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_off_as_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "off"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:False").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_enabled_as_true()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "enabled"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_disabled_as_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "disabled"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:False").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_true_case_insensitive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "TRUE"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:True").ShouldBeTrue();
  }

  public static async Task Should_accept_bool_false_case_insensitive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "FALSE"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("flag:False").ShouldBeTrue();
  }

  public static async Task Should_reject_invalid_bool_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set {flag:bool}")
        .WithHandler((bool flag) => $"flag:{flag}")
        .AsQuery()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "maybe"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }
}

}
