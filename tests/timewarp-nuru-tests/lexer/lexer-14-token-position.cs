#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the position information the lexer records on each token.
#endregion

#region Design
// - EndPosition is Position + Length for every token, and Length equals Value.Length. EndOfInput is the special case:
//   Length 0 and Value "".
// - Whitespace is skipped but still advances positions, so "cmd   {name}  --flag" has tokens at 0, 6, 7, 11, 14, 16.
// - Positions let error reporting point at the exact location of invalid characters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class TokenPositionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TokenPositionTests>();

  public static async Task Should_track_token_start_positions_correctly()
  {
    string pattern = "cmd {name} --flag";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);

    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("cmd");
    tokens[0].Position.ShouldBe(0);

    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].Position.ShouldBe(4);

    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("name");
    tokens[2].Position.ShouldBe(5);

    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[3].Position.ShouldBe(9);

    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.DoubleDash);
    tokens[4].Position.ShouldBe(11);

    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("flag");
    tokens[5].Position.ShouldBe(13);

    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);
    tokens[6].Position.ShouldBe(17);

    await Task.CompletedTask;
  }

  public static async Task Should_track_token_end_positions_correctly()
  {
    string pattern = "cmd {name}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    foreach (Token token in tokens)
    {
      int expectedEndPosition = token.Position + token.Length;
      token.EndPosition.ShouldBe(expectedEndPosition,
        $"Token [{token.RouteTokenType}] '{token.Value}' EndPosition mismatch");
    }

    tokens[0].Position.ShouldBe(0);
    tokens[0].Length.ShouldBe(3);
    tokens[0].EndPosition.ShouldBe(3);

    tokens[1].Position.ShouldBe(4);
    tokens[1].Length.ShouldBe(1);
    tokens[1].EndPosition.ShouldBe(5);

    tokens[2].Position.ShouldBe(5);
    tokens[2].Length.ShouldBe(4);
    tokens[2].EndPosition.ShouldBe(9);

    tokens[3].Position.ShouldBe(9);
    tokens[3].Length.ShouldBe(1);
    tokens[3].EndPosition.ShouldBe(10);

    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);
    tokens[4].Position.ShouldBe(10);
    tokens[4].Length.ShouldBe(0);
    tokens[4].EndPosition.ShouldBe(10);

    await Task.CompletedTask;
  }

  public static async Task Should_track_token_length_matches_value()
  {
    string pattern = "test {parameter:int} --verbose";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    foreach (Token token in tokens)
    {
      token.Length.ShouldBe(token.Value.Length,
        $"Token [{token.RouteTokenType}] '{token.Value}' Length mismatch");
    }

    tokens[0].Value.ShouldBe("test");
    tokens[0].Length.ShouldBe(4);

    tokens[2].Value.ShouldBe("parameter");
    tokens[2].Length.ShouldBe(9);

    tokens[3].Value.ShouldBe(":");
    tokens[3].Length.ShouldBe(1);

    tokens[4].Value.ShouldBe("int");
    tokens[4].Length.ShouldBe(3);

    tokens[6].Value.ShouldBe("--");
    tokens[6].Length.ShouldBe(2);

    tokens[7].Value.ShouldBe("verbose");
    tokens[7].Length.ShouldBe(7);

    Token endToken = tokens[tokens.Count - 1];
    endToken.RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);
    endToken.Value.ShouldBe("");
    endToken.Length.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_track_positions_across_whitespace()
  {
    string pattern = "cmd   {name}  --flag";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);

    tokens[0].Position.ShouldBe(0);
    tokens[0].Value.ShouldBe("cmd");

    tokens[1].Position.ShouldBe(6);
    tokens[1].Value.ShouldBe("{");

    tokens[2].Position.ShouldBe(7);
    tokens[2].Value.ShouldBe("name");

    tokens[3].Position.ShouldBe(11);
    tokens[3].Value.ShouldBe("}");

    tokens[4].Position.ShouldBe(14);
    tokens[4].Value.ShouldBe("--");

    tokens[5].Position.ShouldBe(16);
    tokens[5].Value.ShouldBe("flag");

    tokens[6].Position.ShouldBe(20);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_track_multi_char_token_positions()
  {
    string pattern = "git log --";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);

    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("git");
    tokens[0].Position.ShouldBe(0);
    tokens[0].Length.ShouldBe(3);
    tokens[0].EndPosition.ShouldBe(3);

    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("log");
    tokens[1].Position.ShouldBe(4);
    tokens[1].Length.ShouldBe(3);
    tokens[1].EndPosition.ShouldBe(7);

    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfOptions);
    tokens[2].Value.ShouldBe("--");
    tokens[2].Position.ShouldBe(8);
    tokens[2].Length.ShouldBe(2);
    tokens[2].EndPosition.ShouldBe(10);

    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);
    tokens[3].Position.ShouldBe(10);
    tokens[3].Length.ShouldBe(0);
    tokens[3].EndPosition.ShouldBe(10);

    await Task.CompletedTask;
  }

  public static async Task Should_track_invalid_token_positions()
  {
    string pattern = "cmd @ --flag # value";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token[] invalidTokens = [.. tokens.Where(t => t.RouteTokenType == RouteTokenType.Invalid)];
    invalidTokens.Length.ShouldBe(2, "Should find two invalid tokens");

    invalidTokens[0].Value.ShouldBe("@");
    invalidTokens[0].Position.ShouldBe(4);
    invalidTokens[0].Length.ShouldBe(1);
    invalidTokens[0].EndPosition.ShouldBe(5);

    invalidTokens[1].Value.ShouldBe("#");
    invalidTokens[1].Position.ShouldBe(13);
    invalidTokens[1].Length.ShouldBe(1);
    invalidTokens[1].EndPosition.ShouldBe(14);

    pattern[4].ShouldBe('@');
    pattern[13].ShouldBe('#');

    await Task.CompletedTask;
  }
}
