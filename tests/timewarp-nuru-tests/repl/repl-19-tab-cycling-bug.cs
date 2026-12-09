#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Reproduces the tab completion cycling bug where tabs after the first cycle are read as text input.
#endregion

#region Design
// Expected behavior: "git " plus Tab shows completions (commit, log, status), then each further Tab cycles
// to "git commit", "git log", "git status".
// The old bug typed "commite" after cycling. Cycling to the first completion works.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.TabCyclingBug
{

[TestTag("REPL")]
public class TabCyclingBugTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TabCyclingBugTests>();

  private const string DebugLogPath = "/tmp/repl-19-debug.log";
  private static TestTerminal? Terminal;
  private static NuruApp? App;

  private static void Log(string message)
  {
    File.AppendAllText(DebugLogPath, $"{DateTime.Now:HH:mm:ss.fff} {message}\n");
  }

  public static async Task Setup()
  {
    Log("Setup() started");
    Terminal = new TestTerminal();
    Log("Terminal created");

    App = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("git status")
        .WithHandler(() => { })
        .AsQuery()
        .Done()
      .Map("git commit -m {message}")
        .WithHandler((string message) => 0)
        .AsCommand()
        .Done()
      .Map("git log --count {n:int}")
        .WithHandler((int n) => 0)
        .AsQuery()
        .Done()
      .AddRepl(options => { options.Prompt = "demo> "; })
      .Build();

    Log($"App built: {App?.GetType().Name ?? "null"}");
    await Task.CompletedTask;
  }

  public static async Task CleanUp()
  {
    Terminal?.Dispose();
    Terminal = null;
    App = null;
    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Tab_cycling_should_cycle_through_all_completions()
  {
    Terminal!.QueueKeys("git ");
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueLine("exit");

    Log("About to call RunReplAsync");
    await App!.RunReplAsync();
    Log("RunReplAsync completed");

    Terminal.OutputContains("commit").ShouldBeTrue("Should cycle to 'commit'");
    Terminal.OutputContains("log").ShouldBeTrue("Should cycle to 'log'");
    Terminal.OutputContains("status").ShouldBeTrue("Should cycle to 'status'");

    Terminal.OutputContains("commite").ShouldBeFalse("Should not type characters after cycling");
  }

  [Timeout(5000)]
  public static async Task Tab_cycling_first_completion_works()
  {
    Terminal!.QueueKeys("git ");
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueKey(ConsoleKey.Tab);
    Terminal.QueueLine("exit");

    Log("About to call RunReplAsync (second test)");
    await App!.RunReplAsync();
    Log("RunReplAsync completed (second test)");

    Terminal.OutputContains("Available completions").ShouldBeTrue(
      "Should show completions list"
    );
    Terminal.OutputContains("commit").ShouldBeTrue(
      "Should show 'commit' in completions"
    );
  }
}

}
