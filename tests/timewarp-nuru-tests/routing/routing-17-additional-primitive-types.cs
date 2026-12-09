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

  public static async Task Should_bind_byte_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setbyte {value:byte}").WithHandler((byte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setbyte", "255"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:255").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_byte_zero()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setbyte {value:byte}").WithHandler((byte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setbyte", "0"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:0").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_sbyte_positive()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setsbyte {value:sbyte}").WithHandler((sbyte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setsbyte", "127"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:127").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_sbyte_negative()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setsbyte {value:sbyte}").WithHandler((sbyte value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setsbyte", "-128"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:-128").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setshort {value:short}").WithHandler((short value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setshort", "32767"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:32767").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_negative()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setshort {value:short}").WithHandler((short value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setshort", "-32768"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:-32768").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_ushort_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setushort {value:ushort}").WithHandler((ushort value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setushort", "65535"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:65535").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uint_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setuint {value:uint}").WithHandler((uint value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setuint", "4294967295"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:4294967295").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_ulong_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setulong {value:ulong}").WithHandler((ulong value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setulong", "18446744073709551615"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:18446744073709551615").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setfloat {value:float}").WithHandler((float value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setfloat", "3.14"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:3.14").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_negative()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setfloat {value:float}").WithHandler((float value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setfloat", "-99.5"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:-99.5").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_char_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setchar {value:char}").WithHandler((char value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setchar", "X"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:X").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_char_digit()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("setchar {value:char}").WithHandler((char value) => $"value:{value}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["setchar", "7"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("value:7").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_byte_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("bytes {*values:byte}").WithHandler((byte[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["bytes", "10", "20", "255"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[10,20,255]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_short_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("shorts {*values:short}").WithHandler((short[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["shorts", "-100", "0", "100"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[-100,0,100]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_float_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("floats {*values:float}").WithHandler((float[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["floats", "1.5", "2.5", "3.5"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[1.5,2.5,3.5]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
