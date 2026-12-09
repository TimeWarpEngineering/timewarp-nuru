#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer rejection of angle-bracket parameter syntax.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class InvalidAngleBracketsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InvalidAngleBracketsTests>();

  public static async Task Should_reject_angle_brackets_after_identifier()
  {
    string pattern = "test<param>";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("test");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_angle_brackets_at_start()
  {
    string pattern = "<param>";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(2);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_accept_curly_braces()
  {
    string pattern = "{param}";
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

  public static async Task Should_reject_mixed_bracket_syntax()
  {
    string pattern = "{param>";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("param");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
