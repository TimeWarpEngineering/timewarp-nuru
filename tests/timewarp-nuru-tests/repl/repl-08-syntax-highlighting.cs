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
    IReplRouteProvider routeProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("status");

    result.ShouldContain(SyntaxColors.CommandColor);
    result.ShouldContain(AnsiColors.Reset);

    await Task.CompletedTask;
  }

  public static async Task Should_use_default_color_for_unknown_text()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("unknown");

    result.ShouldContain(SyntaxColors.DefaultTokenColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_long_options()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("--verbose");

    result.ShouldContain(SyntaxColors.KeywordColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_short_options()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("-v");

    result.ShouldContain(SyntaxColors.OperatorColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_string_literals()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("\"hello world\"");

    result.ShouldContain(SyntaxColors.StringColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_numbers()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("42");

    result.ShouldContain(SyntaxColors.NumberColor);

    await Task.CompletedTask;
  }

  public static async Task Should_highlight_mixed_tokens()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider("deploy");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("deploy --env \"production\" -v 42");

    result.ShouldContain(AnsiColors.Reset);
    result.Length.ShouldBeGreaterThan("deploy --env \"production\" -v 42".Length);

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_for_empty_input()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider();

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result = highlighter.Highlight("");

    result.ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_use_command_cache()
  {
    IReplRouteProvider routeProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter highlighter = new(routeProvider, loggerFactory);

    string result1 = highlighter.Highlight("status");
    string result2 = highlighter.Highlight("status");

    result1.ShouldBe(result2);

    await Task.CompletedTask;
  }
  }
}
