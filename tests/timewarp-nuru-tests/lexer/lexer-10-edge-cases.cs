#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer behavior on edge-case route pattern inputs.
#endregion

#region Design
// - Empty and whitespace-only input (spaces, tabs, mixed, newline) produce only EndOfInput.
// - A 150-character identifier exceeds most buffer sizes and must tokenize; real resource names such as AWS can be
//   100+ characters.
// - Adjacent special characters ({ } { ? } { * } { :) must transition rapidly between states without merging.
// - An invalid character such as @ yields an Invalid token and tokenizing continues afterwards.
// - Unicode identifiers (Chinese, Greek, accented Latin) are valid identifiers.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class EdgeCasesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EdgeCasesTests>();

  public static async Task Should_tokenize_empty_string()
  {
    string pattern = "";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(1);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  [Input("   ")]
  [Input("\t\t")]
  [Input(" \t \t ")]
  [Input("\n")]
  [Input(" \n\t ")]
  public static async Task Should_tokenize_only_whitespace(string pattern)
  {
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(1);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_single_character_tokens()
  {
    string pattern = "{ } : ? * |";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Colon);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Question);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_very_long_identifier()
  {
    string longIdentifier = new('a', 150);
    string pattern = $"cmd {longIdentifier}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe(longIdentifier);
    tokens[1].Value.Length.ShouldBe(150);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_adjacent_special_characters()
  {
    string pattern = "{}{?}{*}{:}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(12);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Question);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[8].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[9].RouteTokenType.ShouldBe(RouteTokenType.Colon);
    tokens[10].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[11].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_mixed_valid_invalid_patterns()
  {
    string pattern = "cmd {param} @ --flag";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(8);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("param");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[4].Value.ShouldBe("@");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.DoubleDash);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[6].Value.ShouldBe("flag");
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_unicode_identifiers()
  {
    string pattern = "部署 {名称} αβγ {δ} café";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(10);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("部署");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("名称");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[4].Value.ShouldBe("αβγ");
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[6].Value.ShouldBe("δ");
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[8].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[8].Value.ShouldBe("café");
    tokens[9].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
