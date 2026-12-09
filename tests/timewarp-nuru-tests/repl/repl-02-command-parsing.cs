#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL command-line parsing with quotes and escapes (Section 2 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.CommandParsing
{
  [TestTag("REPL")]
  public class CommandParsingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<CommandParsingTests>();

  public static async Task Should_parse_simple_command()
  {
    string[] result = CommandLineParser.Parse("status");

    result.Length.ShouldBe(1);
    result[0].ShouldBe("status");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multi_word_command()
  {
    string[] result = CommandLineParser.Parse("git status");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("git");
    result[1].ShouldBe("status");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_double_quoted_string()
  {
    string[] result = CommandLineParser.Parse("greet \"John Doe\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("greet");
    result[1].ShouldBe("John Doe");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_quoted_string()
  {
    string[] result = CommandLineParser.Parse("deploy 'production'");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("deploy");
    result[1].ShouldBe("production");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_mixed_quotes()
  {
    string[] result = CommandLineParser.Parse("echo \"Hello\" 'World'");

    result.Length.ShouldBe(3);
    result[0].ShouldBe("echo");
    result[1].ShouldBe("Hello");
    result[2].ShouldBe("World");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_escaped_quotes()
  {
    string[] result = CommandLineParser.Parse("echo \"Hello\\\"World\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("echo");
    result[1].ShouldBe("Hello\"World");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_quoted_strings()
  {
    string[] result = CommandLineParser.Parse("cmd \"\" ''");

    result.Length.ShouldBe(3);
    result[0].ShouldBe("cmd");
    result[1].ShouldBe("");
    result[2].ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unclosed_quotes_gracefully()
  {
    string[] result = CommandLineParser.Parse("echo \"unclosed");

    result.Length.ShouldBeGreaterThanOrEqualTo(1);
    result[0].ShouldBe("echo");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_complex_mixed_pattern()
  {
    string[] result = CommandLineParser.Parse("docker run -d --name \"my container\" nginx");

    result.Length.ShouldBe(6);
    result[0].ShouldBe("docker");
    result[1].ShouldBe("run");
    result[2].ShouldBe("-d");
    result[3].ShouldBe("--name");
    result[4].ShouldBe("my container");
    result[5].ShouldBe("nginx");

    await Task.CompletedTask;
  }
  }
}
