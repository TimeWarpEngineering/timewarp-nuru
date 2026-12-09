#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer tokenization of parameter and option descriptions.
#endregion

#region Design
// - The lexer tokenizes description text after a pipe as ordinary tokens (identifiers, --, braces); extracting the
//   description is the parser's responsibility.
// - With several pipes, all are Pipe tokens; the parser decides which one separates the description.
// - An empty description (pipe at the end) yields Pipe then EndOfInput, and trailing whitespace creates no extra token.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class DescriptionTokenizationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DescriptionTokenizationTests>();

  public static async Task Should_tokenize_simple_description()
  {
    string pattern = "command | help text";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(5);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("command");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[1].Value.ShouldBe("|");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("help");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[3].Value.ShouldBe("text");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_description_with_special_chars()
  {
    string pattern = "cmd | use --force carefully";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("use");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.DoubleDash);
    tokens[3].Value.ShouldBe("--");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[4].Value.ShouldBe("force");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("carefully");
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_description_at_end_of_complex_pattern()
  {
    string pattern = "deploy {env} --dry-run | Deploy to environment";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(11);

    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("deploy");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("env");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.DoubleDash);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("dry-run");

    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Pipe);

    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[7].Value.ShouldBe("Deploy");
    tokens[8].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[8].Value.ShouldBe("to");
    tokens[9].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[9].Value.ShouldBe("environment");
    tokens[10].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_multiple_pipes()
  {
    string pattern = "cmd {a|param desc} | pattern desc";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token[] pipeTokens = [.. tokens.Where(t => t.RouteTokenType == RouteTokenType.Pipe)];
    pipeTokens.Length.ShouldBe(2, "Should find two pipe tokens");

    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[3].Position.ShouldBe(6);

    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[7].Position.ShouldBe(19);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_empty_description_after_pipe()
  {
    string pattern = "command |";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("command");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[1].Value.ShouldBe("|");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_description_with_braces()
  {
    string pattern = "cmd | use {syntax} here";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(8);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Pipe);

    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("use");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[4].Value.ShouldBe("syntax");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[6].Value.ShouldBe("here");
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_trailing_whitespace_in_description()
  {
    string pattern = "cmd | text   ";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("text");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    tokens[tokens.Count - 2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);

    await Task.CompletedTask;
  }
}
