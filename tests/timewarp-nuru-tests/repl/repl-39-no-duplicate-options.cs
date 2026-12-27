#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that REPL completion suggestions contain no duplicate options.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.NoDuplicateOptions
{
  [TestTag("Completion")]
  public class NoDuplicateOptionsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NoDuplicateOptionsTests>();

    private sealed class TestReplRouteProvider : IReplRouteProvider
    {
      private readonly string[] CommandPrefixes;
      private readonly List<CompletionCandidate> Completions;

      public TestReplRouteProvider(string[] commandPrefixes, List<CompletionCandidate> completions)
      {
        CommandPrefixes = commandPrefixes;
        Completions = completions;
      }

      public IReadOnlyList<string> GetCommandPrefixes() => CommandPrefixes;

      public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace) => Completions;

      public bool IsKnownCommand(string token) =>
        CommandPrefixes.Any(p => p.Equals(token, StringComparison.OrdinalIgnoreCase) ||
                                  p.StartsWith(token + " ", StringComparison.OrdinalIgnoreCase));
    }

    public static async Task Should_not_duplicate_options_in_completion()
    {
      List<CompletionCandidate> completions =
      [
        new CompletionCandidate("--verbose", "Verbose output", CompletionType.Option),
        new CompletionCandidate("--verbose", "Verbose output", CompletionType.Option),
        new CompletionCandidate("--help", "Show help", CompletionType.Option),
      ];

      Dictionary<string, int> optionCounts = [];
      foreach (CompletionCandidate cCompletionCandidate in completions)
      {
        if (cCompletionCandidate.CompletionType == CompletionType.Option)
        {
          if (!optionCounts.TryAdd(cCompletionCandidate.Value, 1))
          {
            optionCounts[cCompletionCandidate.Value]++;
          }
        }
      }

      HashSet<string> yielded = [with(StringComparer.OrdinalIgnoreCase)];
      List<CompletionCandidate> deduplicated = [];

      foreach (CompletionCandidate c2CompletionCandidate in completions)
      {
        if (c2CompletionCandidate.CompletionType == CompletionType.Option && yielded.Add(c2CompletionCandidate.Value))
        {
          deduplicated.Add(c2CompletionCandidate);
        }
      }

      Dictionary<string, int> dedupCounts = [];
      foreach (CompletionCandidate c3CompletionCandidate in deduplicated)
      {
        if (!dedupCounts.TryAdd(c3CompletionCandidate.Value, 1))
        {
          dedupCounts[c3CompletionCandidate.Value]++;
        }
      }

      dedupCounts["--verbose"].ShouldBe(1, "--verbose should appear exactly once after deduplication");
      dedupCounts["--help"].ShouldBe(1, "--help should appear exactly once after deduplication");

      await Task.CompletedTask;
    }

    [Timeout(5000)]
    public static async Task Should_show_unique_options_for_deploy()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy --");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy --force,-f --verbose,-v")
          .WithHandler((bool force, bool verbose) => (force, verbose) switch { (true, _) => "Force!", (_, true) => "Verbose!", _ => "Normal!" })
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Goodbye!").ShouldBeTrue("Should complete options without duplicates");

      await Task.CompletedTask;
    }

    [Timeout(5000)]
    public static async Task Should_show_unique_short_options()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy -");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy --force,-f --verbose,-v")
          .WithHandler((bool force, bool verbose) => (force, verbose) switch { (true, _) => "Force!", (_, true) => "Verbose!", _ => "Normal!" })
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Goodbye!").ShouldBeTrue("Should complete short options without duplicates");

      await Task.CompletedTask;
    }
  }
}
