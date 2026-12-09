#region Purpose
// Public entry point that parses route pattern strings into CompiledRoute objects.
#endregion

#region Design
// This source is compiled into both the runtime package and the analyzer assembly (see
// timewarp-nuru-analyzers.csproj), so the generator and the runtime parse patterns with one grammar.
// The ILoggerFactory overload is compiled out under ANALYZER_BUILD: an analyzer must not depend on
// logging. Parse throws PatternException carrying every parse and semantic error; TryParse reports the
// same errors without throwing, for callers (such as validators) that need to keep going.
#endregion

namespace TimeWarp.Nuru;

public static class PatternParser
{
  public static CompiledRoute Parse(string routePattern)
  {
#if !ANALYZER_BUILD
    return Parse(routePattern, null);
#else
    ArgumentNullException.ThrowIfNull(routePattern);
    Parser parser = new();
    Compiler compiler = new();
    ParseResult<Syntax> parseResult = parser.Parse(routePattern);
    if (!parseResult.Success)
    {
      throw new PatternException(routePattern, parseResult.ParseErrors, parseResult.SemanticErrors);
    }

    return compiler.Compile(parseResult.Value!);
#endif
  }
#if !ANALYZER_BUILD
  public static CompiledRoute Parse(string routePattern, ILoggerFactory? loggerFactory)
  {
    ArgumentNullException.ThrowIfNull(routePattern);

    Parser parser = loggerFactory is not null
      ? new Parser(loggerFactory.CreateLogger<Parser>(), loggerFactory)
      : new Parser();
    Compiler compiler = loggerFactory is not null
      ? new Compiler(loggerFactory.CreateLogger<Compiler>())
      : new Compiler();
    ParseResult<Syntax> parseResult = parser.Parse(routePattern);

    if (!parseResult.Success)
    {
      throw new PatternException(routePattern, parseResult.ParseErrors, parseResult.SemanticErrors);
    }

    return compiler.Compile(parseResult.Value!);
  }
#endif

  public static bool TryParse(string routePattern, out CompiledRoute? compiledRoute, out IReadOnlyList<ParseError>? errors, out IReadOnlyList<SemanticError>? semanticErrors)
  {
    compiledRoute = null;
    errors = null;
    semanticErrors = null;

    if (routePattern is null)
    {
      errors = [new NullPatternError(0, 0)];
      return false;
    }

    Parser parser = new();
    Compiler compiler = new();
    ParseResult<Syntax> parseResult = parser.Parse(routePattern);
    errors = parseResult.ParseErrors;
    semanticErrors = parseResult.SemanticErrors;

    if (parseResult.Success)
    {
      compiledRoute = compiler.Compile(parseResult.Value!);
      return true;
    }

    return false;
  }
}
