#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer rejection of options with trailing dashes.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class InvalidTrailingDashesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InvalidTrailingDashesTests>();

  // Trailing dashes indicate incomplete/malformed identifiers
  [Input("test-")]
  [Input("test--")]
  [Input("foo---")]
  [Input("my-command-")]
  public static async Task Should_reject_trailing_dashes(string pattern)
  {
    // Arrange
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    // Assert
    tokens.Count.ShouldBe(2); // Invalid + EndOfInput
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[0].Value.ShouldBe(pattern);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
