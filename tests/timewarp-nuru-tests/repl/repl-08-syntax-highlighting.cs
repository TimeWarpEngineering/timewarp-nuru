#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL syntax highlighting of the input line (Section 8 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.SyntaxHighlighting
{
  [TestTag("REPL")]
  public class SyntaxHighlightingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SyntaxHighlightingTests>();

  private sealed class TestReplRouteProvider : IReplRouteProvider
  {
    private readonly string[] _commandPrefixes;

    public TestReplRouteProvider(params string[] commandPrefixes)
    {
      _commandPrefixes = commandPrefixes;
    }

    public IReadOnlyList<string> GetCommandPrefixes() => _commandPrefixes;

    public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace) => [];

    public bool IsKnownCommand(string token) =>
      _commandPrefixes.Any(p => p.Equals(token, StringComparison.OrdinalIgnoreCase) ||
                                p.StartsWith(token + " ", StringComparison.OrdinalIgnoreCase));
  }

  public static async Task Should_highlight_known_command()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("status");

    result.ShouldContain(SyntaxColors.CommandColor);
    result.ShouldContain(AnsiColors.Reset);

    await Task.CompletedTask;
  }

  public static async Task Should_use_default_color_for_unknown_text()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("unknown");

    result.ShouldContain(SyntaxColors.DefaultTokenColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_long_options()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("--verbose");

    result.ShouldContain(SyntaxColors.KeywordColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_short_options()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("-v");

    result.ShouldContain(SyntaxColors.OperatorColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_string_literals()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("\"hello world\"");

    result.ShouldContain(SyntaxColors.StringColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_numbers()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("42");

    result.ShouldContain(SyntaxColors.NumberColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_mixed_tokens()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider("deploy");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("deploy --env \"production\" -v 42");

    result.ShouldContain(AnsiColors.Reset);
    result.Length.ShouldBeGreaterThan("deploy --env \"production\" -v 42".Length);

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_for_empty_input()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result = syntaxHighlighter.Highlight("");

    result.ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_use_command_cache()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    string result1 = syntaxHighlighter.Highlight("status");
    string result2 = syntaxHighlighter.Highlight("status");

    result1.ShouldBe(result2);

    await Task.CompletedTask;
  }
  }
}
