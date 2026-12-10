#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression tests for REPL console-reader state and screen desync: yank-arg loss, search over-advance, stale
// selection.
#endregion

#region Design
// Selection bounds clamp: a selection captured against a longer buffer must clamp to the current buffer, so
// slicing never throws ArgumentOutOfRangeException. A normal in-range selection is returned unchanged.
// YankLastArg must not silently drop the yank when no older entry exists. The bug removed the yanked text
// without redrawing, so the executed line was "run " and never produced RAN:prod.
// Refining the search pattern keeps the still-matching current entry. The bug jumped to the older "git
// push", so it ran again (PUSH=2, STATUS=1). The fix re-executes "git status" (2 total).
// PersistHistory is false so in-session history is isolated from the shared on-disk file, which keeps the
// premise valid under multi-mode.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.ReaderStateDesync
{

[TestTag("REPL")]
[TestTag("StateDesync")]
public class ReaderStateDesyncTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReaderStateDesyncTests>();

  private static int CountOccurrences(string haystack, string needle) =>
    haystack.Split(needle).Length - 1;

  public static async Task Selection_clamps_stale_bounds_without_throwing()
  {
    Selection selection = new();
    selection.StartAt(2);
    selection.ExtendTo(10);

    const string Buffer = "abcde";

    (int start, int end) = selection.GetClampedBounds(Buffer.Length);

    start.ShouldBe(2);
    end.ShouldBe(5);

    string afterDelete = Buffer[..start] + Buffer[end..];
    afterDelete.ShouldBe("ab");

    selection.GetSelectedText(Buffer).ShouldBe("cde");

    await Task.CompletedTask;
  }

  public static async Task Selection_clamped_bounds_are_ordered_for_in_range_selection()
  {
    Selection selection = new();
    selection.StartAt(1);
    selection.ExtendTo(4);

    const string Buffer = "abcdef";
    (int start, int end) = selection.GetClampedBounds(Buffer.Length);

    start.ShouldBe(1);
    end.ShouldBe(4);
    (start <= end).ShouldBeTrue("clamped bounds must stay ordered");
    (Buffer[..start] + Buffer[end..]).ShouldBe("aef");

    await Task.CompletedTask;
  }

  public static async Task Second_alt_period_with_no_older_entry_keeps_the_yanked_arg()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("deploy prod");
    testTerminal.QueueKeys("run ");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"DEPLOYED:{env}")
        .AsCommand()
        .Done()
      .Map("run {arg}")
        .WithHandler((string arg) => $"RAN:{arg}")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("RAN:prod").ShouldBeTrue("2nd Alt+. must not drop the yanked argument");
  }

  public static async Task Extending_search_pattern_keeps_current_match_when_it_still_matches()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("git push");
    testTerminal.QueueLine("git status");
    testTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    testTerminal.QueueKeys("gi");
    testTerminal.QueueKeys("t");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git push")
        .WithHandler(() => "EXEC-PUSH")
        .AsCommand()
        .Done()
      .Map("git status")
        .WithHandler(() => "EXEC-STATUS")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    CountOccurrences(testTerminal.Output, "EXEC-STATUS")
      .ShouldBe(2, "refining the pattern must keep 'git status' selected (seed + search)");
    CountOccurrences(testTerminal.Output, "EXEC-PUSH")
      .ShouldBe(1, "search must NOT advance to older 'git push' while 'git status' still matches");
  }
}

}
