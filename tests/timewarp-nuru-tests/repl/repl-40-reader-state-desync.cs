#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:package CsCheck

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

using CsCheck;

[TestTag("REPL")]
[TestTag("StateDesync")]
public class ReaderStateDesyncTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReaderStateDesyncTests>();

  private static int CountOccurrences(string haystack, string needle) =>
    haystack.Split(needle).Length - 1;

  public static async Task Session_preserves_kill_ring_and_overwrite_across_prompts()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("xun abc");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Insert);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKeys("r");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run {arg}")
        .WithHandler((string arg) => $"RAN:{arg}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);
    testTerminal.OutputContains("RAN:abc").ShouldBeTrue();
  }

  public static async Task History_replacement_invalidates_yank_pop()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("long text");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.UpArrow);
    testTerminal.QueueKey(ConsoleKey.Y, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = new(["x"], EmptyReplRouteProvider.SharedEmptyReplRouteProvider,
      new ReplOptions(), null, testTerminal);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("x");
  }

  public static async Task Collapsed_selection_does_not_anchor_the_next_selection()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("one two");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKey(ConsoleKey.End);
    testTerminal.QueueKey(ConsoleKey.LeftArrow, shift: true);
    testTerminal.QueueKeys("X");
    testTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = new([], EmptyReplRouteProvider.SharedEmptyReplRouteProvider,
      new ReplOptions(), null, testTerminal);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("one twX");
  }

  private sealed class CompletionRoutes : IReplRouteProvider
  {
    public IReadOnlyList<string> GetCommandPrefixes() => ["deploy", "delete"];

    public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace)
    {
      if (args is not ["de"] || hasTrailingSpace)
        yield break;

      yield return new CompletionCandidate("deploy", null, CompletionType.Command);
      yield return new CompletionCandidate("delete", null, CompletionType.Command);
    }

    public bool IsKnownCommand(string token) => token is "deploy" or "delete";
  }

  public static async Task History_replacement_ends_completion_cycling()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("de");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.UpArrow);
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = new(["status"], new CompletionRoutes(),
      new ReplOptions(), null, testTerminal);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("status");
    testTerminal.OutputContains("Available completions").ShouldBeTrue();
  }

  public static async Task Movement_between_kills_keeps_the_yanked_words_separate()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("one two");
    testTerminal.QueueKey(ConsoleKey.W, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.D, alt: true);
    testTerminal.QueueKey(ConsoleKey.E, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = new([], EmptyReplRouteProvider.SharedEmptyReplRouteProvider,
      new ReplOptions(), null, testTerminal);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe(" one");
  }

  public static async Task Ctrl_D_during_empty_search_returns_eof_before_the_next_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.D, ctrl: true);
    testTerminal.QueueLine("status");
    ReplConsoleReader replConsoleReader = new([], EmptyReplRouteProvider.SharedEmptyReplRouteProvider,
      new ReplOptions(), null, testTerminal);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBeNull();
    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("status");
  }

  public static async Task Random_editing_keys_keep_cursor_inside_text()
  {
    using TestTerminal testTerminal = new();
    ReplConsoleReader replConsoleReader = new(["a", "run 'two words'", "echo ''"], EmptyReplRouteProvider.SharedEmptyReplRouteProvider,
      new ReplOptions { EnableColors = false }, null, testTerminal);
    PCG pcg = PCG.Parse(Check.Seed ?? "0N0XIzNsQ0O2");
    ConsoleKeyInfo[] keys =
    [
      new('a', ConsoleKey.A, false, false, false), new(' ', ConsoleKey.Spacebar, false, false, false),
      Key(ConsoleKey.Backspace), Key(ConsoleKey.Delete), Key(ConsoleKey.Home), Key(ConsoleKey.End),
      Key(ConsoleKey.LeftArrow), Key(ConsoleKey.RightArrow), Key(ConsoleKey.LeftArrow, shift: true),
      Key(ConsoleKey.RightArrow, shift: true), Key(ConsoleKey.A, shift: true, ctrl: true),
      Key(ConsoleKey.U, ctrl: true), Key(ConsoleKey.W, ctrl: true), Key(ConsoleKey.K, ctrl: true),
      Key(ConsoleKey.Y, ctrl: true), Key(ConsoleKey.Y, alt: true), Key(ConsoleKey.OemPeriod, alt: true),
      Key(ConsoleKey.D9, alt: true), Key(ConsoleKey.Y, alt: true, ctrl: true), Key(ConsoleKey.Insert),
      Key(ConsoleKey.Z, ctrl: true), Key(ConsoleKey.Z, ctrl: true, shift: true),
      Key(ConsoleKey.UpArrow), Key(ConsoleKey.DownArrow), Key(ConsoleKey.F8), Key(ConsoleKey.Tab),
      Key(ConsoleKey.R, ctrl: true), Key(ConsoleKey.S, ctrl: true), Key(ConsoleKey.Escape),
      Key(ConsoleKey.Enter, shift: true), Key(ConsoleKey.T, ctrl: true)
    ];

    Gen<ConsoleKeyInfo> keyGen = Gen.OneOf(keys);
    for (int line = 0; line < 32; line++)
    {
      replConsoleReader.BeginLine();
      for (int step = 0; step < 128; step++)
      {
        bool done = await replConsoleReader.DispatchKeyAsync(keyGen.Generate(pcg, null, out _));
        (string text, int cursor) = replConsoleReader.LineState;
        (cursor >= 0 && cursor <= text.Length).ShouldBeTrue($"line {line}, step {step}");
        if (done) break;
      }
    }

    static ConsoleKeyInfo Key(ConsoleKey consoleKey, bool shift = false, bool alt = false, bool ctrl = false) =>
      new('\0', consoleKey, shift, alt, ctrl);
  }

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
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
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
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    CountOccurrences(testTerminal.Output, "EXEC-STATUS")
      .ShouldBe(2, "refining the pattern must keep 'git status' selected (seed + search)");
    CountOccurrences(testTerminal.Output, "EXEC-PUSH")
      .ShouldBe(1, "search must NOT advance to older 'git push' while 'git status' still matches");
  }
}

}
