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
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "something", "--output", "mydest", "--compress"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("source=something").ShouldBeTrue();
    testTerminal.OutputContains("dest=mydest").ShouldBeTrue();
    testTerminal.OutputContains("compress=True").ShouldBeTrue();
  }

  public static async Task Should_match_options_in_same_order_as_pattern()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "something", "--compress", "--output", "mydest"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("source=something").ShouldBeTrue();
    testTerminal.OutputContains("dest=mydest").ShouldBeTrue();
    testTerminal.OutputContains("compress=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_abc()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--alpha", "--beta", "hello", "--gamma"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("alpha=True").ShouldBeTrue();
    testTerminal.OutputContains("beta=hello").ShouldBeTrue();
    testTerminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_cba()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--gamma", "--beta", "world", "--alpha"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("alpha=True").ShouldBeTrue();
    testTerminal.OutputContains("beta=world").ShouldBeTrue();
    testTerminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_three_options_in_any_order_bac()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test --alpha --beta {value} --gamma").WithHandler(
        (bool alpha, string value, bool gamma) =>
          $"alpha={alpha}|beta={value}|gamma={gamma}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "--beta", "foo", "--alpha", "--gamma"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("alpha=True").ShouldBeTrue();
    testTerminal.OutputContains("beta=foo").ShouldBeTrue();
    testTerminal.OutputContains("gamma=True").ShouldBeTrue();
  }

  public static async Task Should_match_optional_options_in_any_order()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --compress? --output? {dest} --verbose?").WithHandler(
        (string source, bool compress, string? dest, bool verbose) =>
          $"source={source}|compress={compress}|dest={dest ?? "NULL"}|verbose={verbose}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "myfile", "--verbose", "--output", "out.tar"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("source=myfile").ShouldBeTrue();
    testTerminal.OutputContains("compress=False").ShouldBeTrue();
    testTerminal.OutputContains("dest=out.tar").ShouldBeTrue();
    testTerminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_match_with_options_interleaved_between_positional_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("copy {source} {dest} --verbose?").WithHandler(
        (string source, string dest, bool verbose) =>
          $"source={source}|dest={dest}|verbose={verbose}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["copy", "file1.txt", "--verbose", "file2.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("source=file1.txt").ShouldBeTrue();
    testTerminal.OutputContains("dest=file2.txt").ShouldBeTrue();
    testTerminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_match_option_with_short_form_in_different_order()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose,-v? --output,-o {file}").WithHandler(
        (bool verbose, string file) =>
          $"verbose={verbose}|file={file}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "-o", "result.dll", "-v"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("file=result.dll").ShouldBeTrue();
    testTerminal.OutputContains("verbose=True").ShouldBeTrue();
  }

  public static async Task Should_fail_when_required_option_missing_regardless_of_order()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup {source} --compress --output {dest}").WithHandler(
        (string source, bool compress, string dest) =>
          $"source={source}|compress={compress}|dest={dest}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "something", "--compress"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_match_required_flag_with_optional_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --output {file?}").WithHandler(
        (string? file) => $"file={file ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--output", "out.dll"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("file=out.dll").ShouldBeTrue();
  }
}

}
