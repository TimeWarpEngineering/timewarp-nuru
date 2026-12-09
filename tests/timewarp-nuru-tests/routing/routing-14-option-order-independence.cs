#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that options match regardless of the order they appear in the arguments.
#endregion

#region Design
// Bug reproduction: backup "something" --output "mydest" --compress must match backup {source} --compress
// --output {dest}.
// The router uses two passes: options are extracted first, then positionals are processed in order, so options
// may appear before, after, or between positional arguments.
// --output {file?} means the flag is required but the value optional, unlike --output? {file} where the flag
// itself is optional.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class OptionOrderIndependenceTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionOrderIndependenceTests>();

  public static async Task Should_match_options_in_different_order_than_pattern()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["backup", "something", "--output", "mydest", "--compress"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("source=something").ShouldBeTrue();
    terminal.OutputContains("dest=mydest").ShouldBeTrue();
    terminal.OutputContains("compress=True").ShouldBeTrue();
  }

  public static async Task Should_match_options_in_same_order_as_pattern()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["backup", "something", "--compress", "--output", "mydest"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("source=something").ShouldBeTrue();
    terminal.OutputContains("dest=mydest").ShouldBeTrue();
    terminal.OutputContains("compress=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_abc()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["test", "--alpha", "--beta", "hello", "--gamma"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("alpha=True").ShouldBeTrue();
    terminal.OutputContains("beta=hello").ShouldBeTrue();
    terminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_cba()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["test", "--gamma", "--beta", "world", "--alpha"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("alpha=True").ShouldBeTrue();
    terminal.OutputContains("beta=world").ShouldBeTrue();
    terminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_bac()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["test", "--beta", "foo", "--alpha", "--gamma"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("alpha=True").ShouldBeTrue();
    terminal.OutputContains("beta=foo").ShouldBeTrue();
    terminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_optional_options_in_any_order()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("backup {source} --compress? --output? {dest} --verbose?").WithHandler(
        (string source, bool compress, string? dest, bool verbose) =>
          $"source={source}|compress={compress}|dest={dest ?? "NULL"}|verbose={verbose}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["backup", "myfile", "--verbose", "--output", "out.tar"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("source=myfile").ShouldBeTrue();
    terminal.OutputContains("compress=False").ShouldBeTrue();
    terminal.OutputContains("dest=out.tar").ShouldBeTrue();
    terminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_match_with_options_interleaved_between_positional_args()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("copy {source} {dest} --verbose?").WithHandler(
        (string source, string dest, bool verbose) =>
          $"source={source}|dest={dest}|verbose={verbose}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["copy", "file1.txt", "--verbose", "file2.txt"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("source=file1.txt").ShouldBeTrue();
    terminal.OutputContains("dest=file2.txt").ShouldBeTrue();
    terminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_match_option_with_short_form_in_different_order()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --verbose,-v? --output,-o {file}").WithHandler(
        (bool verbose, string file) =>
          $"verbose={verbose}|file={file}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "-o", "result.dll", "-v"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("file=result.dll").ShouldBeTrue();
    terminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_fail_when_required_option_missing_regardless_of_order()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["backup", "something", "--compress"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_match_required_flag_with_optional_value()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("build --output {file?}").WithHandler(
        (string? file) => $"file={file ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["build", "--output", "out.dll"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("file=out.dll").ShouldBeTrue();
  }
}

}
