#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer whitespace handling between route pattern tokens.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class WhitespaceHandlingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WhitespaceHandlingTests>();

  // All whitespace variations should produce identical token sequences
  [Input("git log")]          // single space
  [Input("git   log")]         // multiple spaces
  [Input("git\tlog")]          // tab character
  [Input("  git log")]         // leading whitespace
  [Input("git log  ")]         // trailing whitespace
  public static async Task Should_produce_identical_tokens_regardless_of_whitespace(string pattern)
  {
    // Arrange
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert - whitespace quantity and type don't affect tokenization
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
    // Arrange
    string pattern = "{ param }";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert - whitespace separates special chars from identifiers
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
    // Arrange
    string pattern = "{}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert - special chars are self-delimiting
    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_adjacent_parameter_blocks_without_special_token()
  {
    // Arrange
    string pattern = "run {a}{b}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert - lexer tokenizes {a}{b} as two separate parameter groups;
    // the adjacency diagnostic is emitted by the parser, not the lexer.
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
