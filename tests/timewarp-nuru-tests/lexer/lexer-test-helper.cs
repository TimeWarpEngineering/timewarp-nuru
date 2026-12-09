#region Purpose
// Shared helper for lexer tests: builds a Lexer with optional trace logging.
#endregion

namespace TimeWarp.Nuru.Tests.LexerTests;

using Microsoft.Extensions.Logging;

public static class LexerTestHelper
{
  internal static Lexer CreateLexer(string pattern)
  {
    ILogger<Lexer>? logger = null;

    if (Environment.GetEnvironmentVariable("TRACE_LEXER") == "1")
    {
      using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
      {
        builder.SetMinimumLevel(LogLevel.Trace);
        builder.AddConsole();
      });
      logger = loggerFactory.CreateLogger<Lexer>();
    }

    return new Lexer(pattern, logger);
  }

  internal static IReadOnlyList<Token> Tokenize(string pattern)
  {
    Lexer lexer = CreateLexer(pattern);
    return lexer.Tokenize();
  }
}
