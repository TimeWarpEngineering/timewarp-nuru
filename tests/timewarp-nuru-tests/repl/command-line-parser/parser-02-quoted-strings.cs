#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins how CommandLineParser handles quoted strings and escapes when splitting REPL input.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.CommandLineParserTests.QuotedStrings
{

[TestTag("CommandLineParser")]
public class CommandLineParserQuoteTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CommandLineParserQuoteTests>();

  public static async Task Should_parse_double_quoted_string()
  {
    string[] result = CommandLineParser.Parse("greet \"John Doe\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("greet");
    result[1].ShouldBe("John Doe");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_single_quoted_string()
  {
    string[] result = CommandLineParser.Parse("greet 'Jane Smith'");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("greet");
    result[1].ShouldBe("Jane Smith");

    await Task.CompletedTask;
  }

  public static async Task Should_preserve_spaces_inside_quotes()
  {
    string[] result = CommandLineParser.Parse("message \"Hello   World   !\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("message");
    result[1].ShouldBe("Hello   World   !");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_quoted_string()
  {
    string[] result = CommandLineParser.Parse("send \"\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("send");
    result[1].ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_quoted_arguments()
  {
    string[] result = CommandLineParser.Parse("copy \"source file.txt\" \"dest folder/\"");

    result.Length.ShouldBe(3);
    result[0].ShouldBe("copy");
    result[1].ShouldBe("source file.txt");
    result[2].ShouldBe("dest folder/");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_mixed_quoted_and_unquoted()
  {
    string[] result = CommandLineParser.Parse("deploy \"my app\" to production");

    result.Length.ShouldBe(4);
    result[0].ShouldBe("deploy");
    result[1].ShouldBe("my app");
    result[2].ShouldBe("to");
    result[3].ShouldBe("production");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_escaped_quotes_inside_double_quotes()
  {
    string[] result = CommandLineParser.Parse("echo \"Hello \\\"World\\\"\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("echo");
    result[1].ShouldBe("Hello \"World\"");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_escaped_quotes_inside_single_quotes()
  {
    string[] result = CommandLineParser.Parse("echo 'Hello \\'World\\''");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("echo");
    result[1].ShouldBe("Hello 'World'");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_escaped_backslash()
  {
    string[] result = CommandLineParser.Parse("path \"C:\\\\Users\\\\test\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("path");
    result[1].ShouldBe("C:\\Users\\test");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_quote_inside_double_quotes()
  {
    string[] result = CommandLineParser.Parse("message \"It's working\"");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("message");
    result[1].ShouldBe("It's working");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_double_quote_inside_single_quotes()
  {
    string[] result = CommandLineParser.Parse("message 'Say \"hello\"'");

    result.Length.ShouldBe(2);
    result[0].ShouldBe("message");
    result[1].ShouldBe("Say \"hello\"");

    await Task.CompletedTask;
  }
}

}
