#!/usr/bin/env -S dotnet --

#region Purpose
// Pins typed catch-all parameters such as int[] and their conversion errors.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

#pragma warning disable RCS1163 // Unused parameter - expected in negative test cases

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class TypedCatchAllTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TypedCatchAllTests>();

  public static async Task Should_bind_int_array_catch_all_sum_1_2_3()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("sum {*numbers:int}").WithHandler((int[] numbers) => $"numbers:[{string.Join(",", numbers)}]|len:{numbers.Length}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["sum", "1", "2", "3"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("numbers:[1,2,3]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_double_array_catch_all_average_1_5_2_5_3_5()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("average {*values:double}").WithHandler((double[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["average", "1.5", "2.5", "3.5"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[1.5,2.5,3.5]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_bool_array_catch_all_flags_true_false_true()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("flags {*values:bool}").WithHandler((bool[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["flags", "true", "false", "true"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[True,False,True]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_empty_int_array_when_no_args()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("sum {*numbers:int}").WithHandler((int[] numbers) => $"numbers:[{string.Join(",", numbers)}]|len:{numbers.Length}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["sum"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("numbers:[]").ShouldBeTrue();
    terminal.OutputContains("len:0").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_mixed_params_and_typed_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("calc {operation} {*numbers:int}").WithHandler((string operation, int[] numbers) => $"operation:{operation}|numbers:[{string.Join(",", numbers)}]").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["calc", "sum", "10", "20", "30"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("operation:sum").ShouldBeTrue();
    terminal.OutputContains("numbers:[10,20,30]").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_long_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("ids {*values:long}").WithHandler((long[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["ids", "9223372036854775807", "123456789012345"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[9223372036854775807,123456789012345]").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_decimal_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("prices {*values:decimal}").WithHandler((decimal[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["prices", "19.99", "29.99", "39.99"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[19.99,29.99,39.99]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_guid_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("guids {*values:Guid}").WithHandler((Guid[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["guids", "550e8400-e29b-41d4-a716-446655440000", "6ba7b810-9dad-11d1-80b4-00c04fd430c8"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("550e8400-e29b-41d4-a716-446655440000").ShouldBeTrue();
    terminal.OutputContains("6ba7b810-9dad-11d1-80b4-00c04fd430c8").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_datetime_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("schedule {*dates:DateTime}").WithHandler((DateTime[] dates) => $"count:{dates.Length}|first:{dates[0]:yyyy-MM-dd}|second:{dates[1]:yyyy-MM-dd}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["schedule", "2024-01-15", "2024-06-30"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("count:2").ShouldBeTrue();
    terminal.OutputContains("first:2024-01-15").ShouldBeTrue();
    terminal.OutputContains("second:2024-06-30").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_explicit_string_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("echo {*args:string}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]|len:{args.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["echo", "hello", "world"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("args:[hello,world]").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_default_string_array_catch_all_without_type()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("echo {*args}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]|len:{args.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["echo", "hello", "world"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("args:[hello,world]").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_fail_on_invalid_int_conversion()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("sum {*numbers:int}").WithHandler((int[] numbers) => 0).AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["sum", "1", "not-a-number", "3"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_bind_negative_numbers_in_int_array()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("calc {*numbers:int}").WithHandler((int[] numbers) => $"numbers:[{string.Join(",", numbers)}]|len:{numbers.Length}").AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["calc", "-5", "10", "-15"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("numbers:[-5,10,-15]").ShouldBeTrue();
    terminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uint_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("counts {*values:uint}").WithHandler((uint[] values) => $"values:[{string.Join(",", values)}]|len:{values.Length}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["counts", "1", "4294967295"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[1,4294967295]").ShouldBeTrue();
    terminal.OutputContains("len:2").ShouldBeTrue();
  }

  public static async Task Should_fail_on_negative_uint_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("counts {*values:uint}").WithHandler((uint[] values) => values.Length).AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["counts", "1", "-1"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Error: Invalid value in 'values'. Expected: uint[]").ShouldBeTrue();
  }

  public static async Task Should_bind_timespan_array_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("waits {*values:TimeSpan}").WithHandler((TimeSpan[] values) => $"values:[{string.Join(",", values)}]").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["waits", "00:01:00", "00:00:30"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("values:[00:01:00,00:00:30]").ShouldBeTrue();
  }

  public static async Task Should_fail_on_int_overflow_catch_all()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("sum {*ids:int}").WithHandler((int[] ids) => ids.Length).AsCommand().Done()
      .Build();

    int exitCode = await app.RunAsync(["sum", "1", "99999999999"]);

    exitCode.ShouldBe(1);
    terminal.ErrorContains("Error: Invalid value in 'ids'. Expected: int[]").ShouldBeTrue();
  }

  public static async Task Should_bind_and_reject_repeated_uint_option()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("process --id {id:uint}*").WithHandler((uint[] id) => $"ids:[{string.Join(",", id)}]").AsCommand().Done()
      .Build();

    int okExit = await app.RunAsync(["process", "--id", "7", "--id", "8"]);
    int badExit = await app.RunAsync(["process", "--id", "7", "--id", "-8"]);

    okExit.ShouldBe(0);
    terminal.OutputContains("ids:[7,8]").ShouldBeTrue();
    badExit.ShouldBe(1);
    terminal.ErrorContains("Error: Invalid value in option").ShouldBeTrue();
  }

  public static async Task Should_bind_datetimeoffset_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("at {when:DateTimeOffset}").WithHandler((DateTimeOffset when) => $"offset:{when.Offset.TotalHours}|year:{when.Year}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["at", "2024-01-15T10:00:00+02:00"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("offset:2|year:2024").ShouldBeTrue();
  }

  public static async Task Should_bind_version_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("pin {v:Version}").WithHandler((Version v) => $"major:{v.Major}|minor:{v.Minor}").AsQuery().Done()
      .Build();

    int okExit = await app.RunAsync(["pin", "3.1.4"]);
    int badExit = await app.RunAsync(["pin", "not-a-version"]);

    okExit.ShouldBe(0);
    terminal.OutputContains("major:3|minor:1").ShouldBeTrue();
    badExit.ShouldBe(1);
  }

  public static async Task Should_bind_uri_fileinfo_and_directoryinfo_lists()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("files {*files:FileInfo}").WithHandler((FileInfo[] files) => $"files:{string.Join(",", files.Select(f => f.Name))}").AsCommand().Done()
      .Map("urls {*urls:uri}").WithHandler((Uri[] urls) => $"hosts:{string.Join(",", urls.Select(u => u.Host))}").AsCommand().Done()
      .Map("dirs --dir {dir:DirectoryInfo}*").WithHandler((DirectoryInfo[] dir) => $"dirs:{string.Join(",", dir.Select(d => d.Name))}").AsCommand().Done()
      .Build();

    (await app.RunAsync(["files", "a.txt", "b.cs"])).ShouldBe(0);
    (await app.RunAsync(["urls", "https://one.example", "https://two.example"])).ShouldBe(0);
    (await app.RunAsync(["dirs", "--dir", "src", "--dir", "tests"])).ShouldBe(0);

    terminal.OutputContains("files:a.txt,b.cs").ShouldBeTrue();
    terminal.OutputContains("hosts:one.example,two.example").ShouldBeTrue();
    terminal.OutputContains("dirs:src,tests").ShouldBeTrue();
  }
}

}
