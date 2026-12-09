#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer error reporting for malformed route patterns.
#endregion

#region Design
// - Invalid tokens carry accurate positions (zero-indexed) for error messages, and their ToString() names the token
//   type, the invalid character, and the position.
// - The lexer keeps tokenizing after an invalid character at the start, middle, or end of the pattern, and with
//   several invalid tokens; the last token is still EndOfInput.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class ErrorReportingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ErrorReportingTests>();

  public static async Task Should_include_position_in_invalid_token()
  {
    string pattern = "cmd @ option";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token? invalidToken = tokens.FirstOrDefault(t => t.RouteTokenType == RouteTokenType.Invalid);
    invalidToken.ShouldNotBeNull("Expected to find an Invalid token");

    invalidToken.RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    invalidToken.Value.ShouldBe("@");
    invalidToken.Position.ShouldBe(4, "@ character is at position 4");
    invalidToken.Length.ShouldBe(1, "@ is a single character");
    invalidToken.EndPosition.ShouldBe(5, "EndPosition = Position + Length");

    await Task.CompletedTask;
  }

  public static async Task Should_have_descriptive_toString_for_invalid_token()
  {
    string pattern = "test # value";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token? invalidToken = tokens.FirstOrDefault(t => t.RouteTokenType == RouteTokenType.Invalid);
    invalidToken.ShouldNotBeNull();

    string diagnosticString = invalidToken.ToString();

    diagnosticString.ShouldContain("Invalid");
    diagnosticString.ShouldContain("#");
    diagnosticString.ShouldContain("5");

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_multiple_invalid_tokens()
  {
    string pattern = "cmd @ param # value";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token[] invalidTokens = [.. tokens.Where(t => t.RouteTokenType == RouteTokenType.Invalid)];
    invalidTokens.Length.ShouldBe(2, "Should find two invalid tokens");

    invalidTokens[0].Value.ShouldBe("@");
    invalidTokens[0].Position.ShouldBe(4);

    invalidTokens[1].Value.ShouldBe("#");
    invalidTokens[1].Position.ShouldBe(12);

    await Task.CompletedTask;
  }

  public static async Task Should_detect_invalid_token_at_start()
  {
    string pattern = "@cmd {param}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBeGreaterThan(0);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[0].Value.ShouldBe("@");
    tokens[0].Position.ShouldBe(0, "Invalid token at start has position 0");

    tokens.Any(t => t.RouteTokenType == RouteTokenType.Identifier && t.Value == "cmd").ShouldBeTrue();
    tokens.Any(t => t.RouteTokenType == RouteTokenType.LeftBrace).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_detect_invalid_token_at_end()
  {
    string pattern = "cmd {param} @";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    Token? invalidToken = tokens.FirstOrDefault(t => t.RouteTokenType == RouteTokenType.Invalid);
    invalidToken.ShouldNotBeNull();
    invalidToken.Value.ShouldBe("@");
    invalidToken.Position.ShouldBe(12, "@ is at position 12");

    tokens[tokens.Count - 1].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);
    tokens[tokens.Count - 2].ShouldBe(invalidToken);

    await Task.CompletedTask;
  }

  public static async Task Should_detect_invalid_token_in_middle()
  {
    string pattern = "deploy {env} @ --force";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[0].Value.ShouldBe("deploy");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);

    Token? invalidToken = tokens.FirstOrDefault(t => t.RouteTokenType == RouteTokenType.Invalid);
    invalidToken.ShouldNotBeNull();
    invalidToken.Value.ShouldBe("@");
    invalidToken.Position.ShouldBe(13);

    tokens.Any(t => t.RouteTokenType == RouteTokenType.DoubleDash).ShouldBeTrue("Should find -- after error");
    tokens.Any(t => t.RouteTokenType == RouteTokenType.Identifier && t.Value == "force").ShouldBeTrue("Should find 'force' after error");

    await Task.CompletedTask;
  }
}
