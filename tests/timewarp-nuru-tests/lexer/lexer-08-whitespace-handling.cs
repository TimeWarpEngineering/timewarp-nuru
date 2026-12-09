#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer whitespace handling between route pattern tokens.
#endregion

#region Design
// - Every whitespace variation (single or multiple spaces, tab, leading, trailing) must produce an identical token
//   sequence.
// - Adjacency diagnostics are emitted by the parser, not the lexer.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class WhitespaceHandlingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WhitespaceHandlingTests>();

  [Input("git log")]
  [Input("git   log")]
  [Input("git\tlog")]
  [Input("  git log")]
  [Input("git log  ")]
  public static async Task Should_produce_identical_tokens_regardless_of_whitespace(string pattern)
  {
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("git");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("log");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_whitespace_around_special_characters()
  {
    string pattern = "{ param }";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("param");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_no_whitespace_between_special_characters()
  {
    string pattern = "{}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_adjacent_parameter_blocks_without_special_token()
  {
    string pattern = "run {a}{b}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(8);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("run");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("a");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("b");
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
