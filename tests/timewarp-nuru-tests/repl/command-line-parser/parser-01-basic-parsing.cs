#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins basic CommandLineParser tokenizing of plain command lines into argument arrays.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.CommandLineParserTests.BasicParsing
{

[TestTag("CommandLineParser")]
public class CommandLineParserBasicTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CommandLineParserBasicTests>();

  public static async Task Should_parse_simple_command()
  {
    string[] result = CommandLineParser.Parse("status");

    result.Length.ShouldBe(1);
    result[0].ShouldBe("status");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_command_with_argument()
  {
    string[] result = CommandLineParser.Parse("greet John");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("greet");
    result[1].ShouldBe("John");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_arguments()
  {
    string[] result = CommandLineParser.Parse("deploy staging v1.0 fast");

    result.Length.ShouldBe(4);
    result[0].ShouldBe("deploy");
    result[1].ShouldBe("staging");
    result[2].ShouldBe("v1.0");
    result[3].ShouldBe("fast");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_input()
  {
    string[] result = CommandLineParser.Parse("");

    result.Length.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_whitespace_only_input()
  {
    string[] result = CommandLineParser.Parse("   \t  ");

    result.Length.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_spaces_between_arguments()
  {
    string[] result = CommandLineParser.Parse("greet    John    Doe");

    result.Length.ShouldBe(3);
    result[0].ShouldBe("greet");
    result[1].ShouldBe("John");
    result[2].ShouldBe("Doe");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_leading_and_trailing_whitespace()
  {
    string[] result = CommandLineParser.Parse("  status  ");

    result.Length.ShouldBe(1);
    result[0].ShouldBe("status");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_options_with_dashes()
  {
    string[] result = CommandLineParser.Parse("build --config Release --verbose");

    result.Length.ShouldBe(4);
    result[0].ShouldBe("build");
    result[1].ShouldBe("--config");
    result[2].ShouldBe("Release");
    result[3].ShouldBe("--verbose");

    await Task.CompletedTask;
  }
}

}
