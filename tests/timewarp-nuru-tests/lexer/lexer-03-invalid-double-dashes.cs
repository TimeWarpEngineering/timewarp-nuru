#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer rejection of invalid double-dash option syntax.
#endregion

#region Design
// - A double dash embedded in an identifier makes the whole identifier Invalid.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class InvalidDoubleDashesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InvalidDoubleDashesTests>();

  [Input("test--case")]
  [Input("foo--bar--baz")]
  [Input("my--option")]
  [Input("a--b")]
  public static async Task Should_reject_double_dashes_within_identifiers(string pattern)
  {
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(2);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[0].Value.ShouldBe(pattern);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }
}
