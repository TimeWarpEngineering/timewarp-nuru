#region Purpose
// LoggerMessage.Define definitions for parsing logs, avoiding allocations when logging is disabled.
#endregion

#if !ANALYZER_BUILD
namespace TimeWarp.Nuru;

internal static class ParsingLoggerMessages
{
  internal static readonly Action<ILogger, string, Exception?> StartingLexicalAnalysis =
    LoggerMessage.Define<string>(
      LogLevel.Trace,
      new EventId(1050, "StartingLexicalAnalysis"),
      "Starting lexical analysis of: '{Input}'");

  internal static readonly Action<ILogger, int, Exception?> CompletedLexicalAnalysis =
    LoggerMessage.Define<int>(
      LogLevel.Trace,
      new EventId(1051, "CompletedLexicalAnalysis"),
      "Lexical analysis complete. Generated {TokenCount} tokens");

  internal static readonly Action<ILogger, string, Exception?> ParsingPattern =
    LoggerMessage.Define<string>(
      LogLevel.Debug,
      new EventId(1100, "ParsingPattern"),
      "Parsing pattern: '{Pattern}'");

  internal static readonly Action<ILogger, string, Exception?> DumpingTokens =
    LoggerMessage.Define<string>(
      LogLevel.Trace,
      new EventId(1101, "DumpingTokens"),
      "Tokens: {Tokens}");

  internal static readonly Action<ILogger, string, Exception?> DumpingAst =
    LoggerMessage.Define<string>(
      LogLevel.Debug,
      new EventId(1102, "DumpingAst"),
      "AST: {Ast}");

  internal static readonly Action<ILogger, string, Exception?> SettingBooleanOptionParameter =
    LoggerMessage.Define<string>(
      LogLevel.Debug,
      new EventId(1103, "SettingBooleanOptionParameter"),
      "Setting boolean option parameter name to: '{ParameterName}'");
}
#endif
