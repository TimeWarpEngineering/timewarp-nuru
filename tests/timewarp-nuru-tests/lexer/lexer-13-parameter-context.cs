#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lexer tokenization of parameters in their surrounding context.
#endregion

#region Design
// - The lexer has no notion of enum syntax: {mode:dev|staging|prod} tokenizes the pipes normally and the parser
//   interprets them.
// - Malformed braces are tokenized individually ({{name}}, unclosed {name); the parser reports the nesting or balance
//   error.
// - A double dash inside a parameter name makes that whole identifier one Invalid token.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

[TestTag("Lexer")]
public class ParameterContextTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ParameterContextTests>();

  public static async Task Should_tokenize_simple_parameter()
  {
    string pattern = "{name}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[0].Value.ShouldBe("{");
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("name");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[2].Value.ShouldBe("}");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_typed_parameter()
  {
    string pattern = "{count:int}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(6);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("count");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Colon);
    tokens[2].Value.ShouldBe(":");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[3].Value.ShouldBe("int");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_optional_parameter()
  {
    string pattern = "{value?}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(5);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("value");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Question);
    tokens[2].Value.ShouldBe("?");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_catchall_parameter()
  {
    string pattern = "{*args}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(5);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Asterisk);
    tokens[1].Value.ShouldBe("*");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("args");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_detect_invalid_double_dash_in_parameter()
  {
    string pattern = "{invalid--name}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(4);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Invalid);
    tokens[1].Value.ShouldBe("invalid--name");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_combined_type_and_optional()
  {
    string pattern = "{seconds:int?}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(7);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("seconds");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Colon);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[3].Value.ShouldBe("int");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Question);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_tokenize_enum_values_with_pipes()
  {
    string pattern = "{mode:dev|staging|prod}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(10);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("mode");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Colon);
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[3].Value.ShouldBe("dev");
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[5].Value.ShouldBe("staging");
    tokens[6].RouteTokenType.ShouldBe(RouteTokenType.Pipe);
    tokens[7].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[7].Value.ShouldBe("prod");
    tokens[8].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[9].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_detect_nested_braces()
  {
    string pattern = "{{name}}";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(6);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[2].Value.ShouldBe("name");
    tokens[3].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[4].RouteTokenType.ShouldBe(RouteTokenType.RightBrace);
    tokens[5].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    await Task.CompletedTask;
  }

  public static async Task Should_detect_unclosed_brace()
  {
    string pattern = "{name";
    Lexer lexer = CreateLexer(pattern);
    IReadOnlyList<Token> tokens = lexer.Tokenize();

    tokens.Count.ShouldBe(3);
    tokens[0].RouteTokenType.ShouldBe(RouteTokenType.LeftBrace);
    tokens[1].RouteTokenType.ShouldBe(RouteTokenType.Identifier);
    tokens[1].Value.ShouldBe("name");
    tokens[2].RouteTokenType.ShouldBe(RouteTokenType.EndOfInput);

    tokens.Any(t => t.RouteTokenType == RouteTokenType.RightBrace).ShouldBeFalse("Should not have closing brace");

    await Task.CompletedTask;
  }
}
