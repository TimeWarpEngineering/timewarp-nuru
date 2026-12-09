#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer handling of multi-character short options.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class MultiCharShortOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultiCharShortOptionsTests>();

  // Multi-character short options (real-world patterns like dotnet -bl)
  [Input("-test", "test")]
  [Input("-bl", "bl")]
  [Input("-verbosity", "verbosity")]
  [Input("-abc", "abc")]
  public static async Task Should_tokenize_multi_char_short_options(string pattern, string expectedIdentifier)
  {
    // Arrange
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert
    tokens.Count.ShouldBe(3); // SingleDash + Identifier + EndOfInput
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.SingleDash);
    tokens[0].Value.ShouldBe("-");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe(expectedIdentifier);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
