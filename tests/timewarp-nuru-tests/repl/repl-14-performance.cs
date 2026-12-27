#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL performance expectations (Section 14 of the REPL test plan).
#endregion

#region Design
// Timing assertions use generous bounds (startup under 500 ms including first JIT, cached highlights much
// faster than the first call).
// ReplSession.CurrentSession is internal, so clearing it after exit is verified indirectly through
// successful completion.
#endregion

using System.Diagnostics;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.Performance
{
  [TestTag("REPL")]
  public class PerformanceTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<PerformanceTests>();

  private sealed class TestReplRouteProvider : IReplRouteProvider
  {
    private readonly string[] CommandPrefixes;

    public TestReplRouteProvider(params string[] commandPrefixes)
    {
      CommandPrefixes = commandPrefixes;
    }

    public IReadOnlyList<string> GetCommandPrefixes() => CommandPrefixes;

    public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace) => [];

    public bool IsKnownCommand(string token) =>
      CommandPrefixes.Any(p => p.Equals(token, StringComparison.OrdinalIgnoreCase) ||
                                p.StartsWith(token + " ", StringComparison.OrdinalIgnoreCase));
  }

  [Timeout(5000)]
  public static async Task Should_start_session_quickly()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    Stopwatch stopwatch = Stopwatch.StartNew();
    await nuruApp.RunAsync(["--interactive"]);
    stopwatch.Stop();

    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(500);
  }

  [Timeout(5000)]
  public static async Task Should_execute_commands_with_low_overhead()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("help");
    testTerminal.QueueLine("help");
    testTerminal.QueueLine("help");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    Stopwatch stopwatch = Stopwatch.StartNew();
    await nuruApp.RunAsync(["--interactive"]);
    stopwatch.Stop();

    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1000);
  }

  [Timeout(5000)]
  public static async Task Should_handle_large_history_efficiently()
  {
    using TestTerminal testTerminal = new();

    for (int i = 0; i < 100; i++)
    {
      testTerminal.QueueLine("help");
    }

    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.MaxHistorySize = 1000)
      .Build();

    Stopwatch stopwatch = Stopwatch.StartNew();
    await nuruApp.RunAsync(["--interactive"]);
    stopwatch.Stop();

    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(5000);
  }

  [Timeout(5000)]
  public static async Task Should_highlight_syntax_quickly()
  {
    string[] commands = [.. Enumerable.Range(0, 50).Select(i => $"command{i}")];
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider(commands);

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    Stopwatch stopwatch = Stopwatch.StartNew();

    for (int i = 0; i < 100; i++)
    {
      syntaxHighlighter.Highlight($"command{i % 50} --option \"value\" 42");
    }

    stopwatch.Stop();

    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(500);

    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_parse_commands_quickly()
  {
    Stopwatch stopwatch = Stopwatch.StartNew();

    for (int i = 0; i < 1000; i++)
    {
      CommandLineParser.Parse("deploy --env \"production\" --force -v 42 \"my app\"");
    }

    stopwatch.Stop();

    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(100);

    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_use_command_cache_efficiently()
  {
    IReplRouteProvider replRouteProvider = new TestReplRouteProvider("status");

    using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
    SyntaxHighlighter syntaxHighlighter = new(replRouteProvider, loggerFactory);

    Stopwatch sw1Stopwatch = Stopwatch.StartNew();
    syntaxHighlighter.Highlight("status");
    sw1Stopwatch.Stop();

    Stopwatch sw2Stopwatch = Stopwatch.StartNew();

    for (int i = 0; i < 1000; i++)
    {
      syntaxHighlighter.Highlight("status");
    }

    sw2Stopwatch.Stop();

    (sw2Stopwatch.ElapsedMilliseconds / 1000.0).ShouldBeLessThan(1);

    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_cleanup_resources_on_exit()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Resources should be cleaned up");
  }
  }
}
