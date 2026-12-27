#!/usr/bin/env -S dotnet --

#region Purpose
// Pins route parameter binding for additional primitive types beyond string and int.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class AdditionalPrimitiveTypeTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AdditionalPrimitiveTypeTests>();

  public static async Task Should_bind_date_and_reject_invalid_date()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("date {value:dateonly}").WithHandler((DateOnly value) => $"date:{value:O}").AsQuery().Done()
      .Build();

    (await nuruApp.RunAsync(["date", "2024-12-25"])).ShouldBe(0);
    testTerminal.OutputContains("date:2024-12-25").ShouldBeTrue();

    (await nuruApp.RunAsync(["date", "not-a-date"])).ShouldBe(1);
    testTerminal.ErrorContains("not-a-date").ShouldBeTrue();
  }

  public static async Task Should_bind_supplied_nullable_date()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("since {value:dateonly?}").WithHandler((DateOnly? value) => $"since:{value:O}").AsQuery().Done()
      .Build();

    (await nuruApp.RunAsync(["since", "2024-01-01"])).ShouldBe(0);
    testTerminal.OutputContains("since:2024-01-01").ShouldBeTrue();
  }

  public static async Task Should_bind_time_and_reject_invalid_time()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("time {value:timeonly}").WithHandler((TimeOnly value) => $"time:{value:O}").AsQuery().Done()
      .Build();

    (await nuruApp.RunAsync(["time", "14:30:00"])).ShouldBe(0);
    testTerminal.OutputContains("time:14:30:00").ShouldBeTrue();

    (await nuruApp.RunAsync(["time", "not-a-time"])).ShouldBe(1);
    testTerminal.ErrorContains("not-a-time").ShouldBeTrue();
  }

  public static async Task Should_bind_byte_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setbyte {value:byte}").WithHandler((byte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setbyte", "255"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:255").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_byte_zero()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setbyte {value:byte}").WithHandler((byte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setbyte", "0"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:0").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_sbyte_positive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setsbyte {value:sbyte}").WithHandler((sbyte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setsbyte", "127"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:127").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_sbyte_negative()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setsbyte {value:sbyte}").WithHandler((sbyte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setsbyte", "-128"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:-128").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setshort {value:short}").WithHandler((short value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setshort", "32767"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:32767").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_negative()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setshort {value:short}").WithHandler((short value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setshort", "-32768"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:-32768").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_ushort_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setushort {value:ushort}").WithHandler((ushort value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setushort", "65535"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:65535").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uint_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setuint {value:uint}").WithHandler((uint value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setuint", "4294967295"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:4294967295").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_ulong_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setulong {value:ulong}").WithHandler((ulong value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setulong", "18446744073709551615"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:18446744073709551615").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setfloat {value:float}").WithHandler((float value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setfloat", "3.14"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:3.14").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_negative()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setfloat {value:float}").WithHandler((float value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setfloat", "-99.5"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:-99.5").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_char_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setchar {value:char}").WithHandler((char value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setchar", "X"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:X").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_char_digit()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("setchar {value:char}").WithHandler((char value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["setchar", "7"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:7").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_byte_array_catch_all()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("bytes {*values:byte}").WithHandler((byte[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["bytes", "10", "20", "255"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("values:[10,20,255]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_array_catch_all()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("shorts {*values:short}").WithHandler((short[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["shorts", "-100", "0", "100"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("values:[-100,0,100]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_array_catch_all()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("floats {*values:float}").WithHandler((float[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["floats", "1.5", "2.5", "3.5"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("values:[1.5,2.5,3.5]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
