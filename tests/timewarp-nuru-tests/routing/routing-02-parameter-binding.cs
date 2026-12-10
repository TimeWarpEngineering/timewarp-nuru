#!/usr/bin/env -S dotnet --

#region Purpose
// Pins binding of route parameters to handler arguments.
#endregion

#region Design
// A type conversion failure returns exit code 1 with an error message and the handler is not invoked.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

  [TestTag("Routing")]
  public class ParameterBindingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ParameterBindingTests>();

    public static async Task Should_bind_string_parameter_greet_Alice()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("greet {name}").WithHandler((string name) => $"name:{name}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["greet", "Alice"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("name:Alice").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_integer_parameter_delay_500()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("delay {ms:int}").WithHandler((int ms) => $"ms:{ms}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["delay", "500"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("ms:500").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_not_bind_integer_parameter_delay_abc()
    {
      using TestTerminal testTerminal = new();
#pragma warning disable RCS1163 // Unused parameter
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("delay {ms:int}").WithHandler((int ms) => $"ms:{ms}").AsQuery().Done()
        .Build();
#pragma warning restore RCS1163 // Unused parameter

      int exitCode = await nuruApp.RunAsync(["delay", "abc"]);

      exitCode.ShouldBe(1);
      testTerminal.ErrorContains("Error:").ShouldBeTrue();
      testTerminal.OutputContains("ms:").ShouldBeFalse();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_double_parameter_calculate_3_14()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("calculate {value:double}").WithHandler((double value) => $"value:{value}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["calculate", "3.14"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("value:3.14").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_bool_parameter_set_true()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("set {flag:bool}").WithHandler((bool flag) => $"flag:{flag}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["set", "true"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("flag:True").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_bool_parameter_set_false()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("set {flag:bool}").WithHandler((bool flag) => $"flag:{flag}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["set", "false"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("flag:False").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_bind_multiple_parameters_connect_localhost_8080()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("connect {host} {port:int}").WithHandler((string host, int port) => $"host:{host},port:{port}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["connect", "localhost", "8080"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("host:localhost,port:8080").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_not_bind_type_mismatch_age_twenty()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("age {years:int}").WithHandler((int years) => $"years:{years}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["age", "twenty"]);

      exitCode.ShouldBe(1);
      testTerminal.ErrorContains("Error:").ShouldBeTrue();
      testTerminal.OutputContains("years:").ShouldBeFalse();

      await Task.CompletedTask;
    }
  }

}
