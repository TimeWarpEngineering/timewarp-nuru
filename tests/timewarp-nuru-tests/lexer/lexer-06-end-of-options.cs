#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer tokenization of the end-of-options separator.
#endregion

#region Design
// - In `--foo --` the first `--` is a DoubleDash option prefix and the second is the EndOfOptions separator.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class EndOfOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EndOfOptionsTests>();

  public static async Task Should_tokenize_end_of_options_after_commands()
  {
    string pattern = "git log --";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("git");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("log");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[2].Value.ShouldBe("--");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_in_middle_of_pattern()
  {
    string pattern = "exec -- {*args}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("exec");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[1].Value.ShouldBe("--");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[4].Value.ShouldBe("args");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_at_start()
  {
    string pattern = "-- something";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[0].Value.ShouldBe("--");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("something");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_multiple_end_of_options_separators()
  {
    string pattern = "git log -- foo -- bar";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("git");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("log");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[2].Value.ShouldBe("--");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[3].Value.ShouldBe("foo");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[4].Value.ShouldBe("--");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("bar");
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_distinguish_option_double_dash_from_separator()
  {
    string pattern = "exec --env {e}* -- {*cmd}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(13);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("exec");

    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.DoubleDash);
    tokens[1].Value.ShouldBe("--");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("env");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[4].Value.ShouldBe("e");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);

    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[7].Value.ShouldBe("--");
    tokens[8].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[9].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[10].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[10].Value.ShouldBe("cmd");
    tokens[11].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[12].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_followed_by_tab()
  {
    string pattern = "--\tx";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[0].Value.ShouldBe("--");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("x");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_followed_by_carriage_return()
  {
    string pattern = "--\rx";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[0].Value.ShouldBe("--");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("x");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_followed_by_newline()
  {
    string pattern = "--\nx";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[0].Value.ShouldBe("--");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("x");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_end_of_options_with_tab_separator()
  {
    string pattern = "git log --\t{*args}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(8);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("git");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("log");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[2].Value.ShouldBe("--");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("args");
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
