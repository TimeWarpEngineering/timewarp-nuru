#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL kill ring behavior (PSReadLine kill and yank operations).
#endregion

#region Design
// Consecutive kills append to one kill ring entry. Typing a character resets kill tracking so the next kill
// starts a new entry. The ring overwrites the oldest entry when capacity is exceeded.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.KillRingTests
{

[TestTag("REPL")]
public class KillRingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<KillRingTests>();

  public static async Task Should_add_text_to_kill_ring()
  {
    KillRing killRing = new();

    killRing.Add("hello");

    killRing.ItemCount.ShouldBe(1);
    killRing.IsEmpty.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_yank_most_recent_text()
  {
    KillRing killRing = new();
    killRing.Add("first");
    killRing.Add("second");
    killRing.Add("third");

    string? yanked = killRing.Yank();

    yanked.ShouldBe("third");

    await Task.CompletedTask;
  }

  public static async Task Should_cycle_through_ring_with_yank_pop()
  {
    KillRing killRing = new();
    killRing.Add("first");
    killRing.Add("second");
    killRing.Add("third");
    killRing.Yank();

    killRing.YankPop().ShouldBe("second");
    killRing.YankPop().ShouldBe("first");
    killRing.YankPop().ShouldBe("third");

    await Task.CompletedTask;
  }

  public static async Task Should_append_to_last_entry_when_consecutive_kills()
  {
    KillRing killRing = new();
    killRing.Add("hello");

    killRing.AppendToLast(" world", prepend: false);

    killRing.Yank().ShouldBe("hello world");

    await Task.CompletedTask;
  }

  public static async Task Should_prepend_to_last_entry_for_backward_kills()
  {
    KillRing killRing = new();
    killRing.Add("world");

    killRing.AppendToLast("hello ", prepend: true);

    killRing.Yank().ShouldBe("hello world");

    await Task.CompletedTask;
  }

  public static async Task Should_not_allow_yank_pop_without_prior_yank()
  {
    KillRing killRing = new();
    killRing.Add("text");

    string? result = killRing.YankPop();

    result.ShouldBeNull();
    killRing.CanYankPop.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_respect_ring_capacity()
  {
    KillRing killRing = new(capacity: 3);

    killRing.Add("first");
    killRing.Add("second");
    killRing.Add("third");
    killRing.Add("fourth");

    killRing.ItemCount.ShouldBe(3);
    killRing.Yank().ShouldBe("fourth");
    killRing.YankPop().ShouldBe("third");
    killRing.YankPop().ShouldBe("second");
    killRing.YankPop().ShouldBe("fourth");

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_from_empty_ring()
  {
    KillRing killRing = new();

    killRing.Yank().ShouldBeNull();
    killRing.YankPop().ShouldBeNull();
    killRing.IsEmpty.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_ignore_empty_text_on_add()
  {
    KillRing killRing = new();

    killRing.Add("");
    killRing.Add(null!);

    killRing.IsEmpty.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_clear_ring()
  {
    KillRing killRing = new();
    killRing.Add("text");
    killRing.Yank();

    killRing.Clear();

    killRing.IsEmpty.ShouldBeTrue();
    killRing.CanYankPop.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_kill_line_to_end_with_ctrl_k()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.K, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("KillLine should remove text after cursor");

    await Task.CompletedTask;
  }

  public static async Task Should_kill_backward_to_line_start_with_ctrl_u()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("BackwardKillInput should remove text before cursor");

    await Task.CompletedTask;
  }

  public static async Task Should_kill_word_backward_with_ctrl_w()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.W, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.W, ctrl: true);
    testTerminal.QueueKeys("greeting");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greeting")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("UnixWordRubout should delete words backward");

    await Task.CompletedTask;
  }

  public static async Task Should_yank_killed_text_with_ctrl_y()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.K, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Yank should restore killed text");

    await Task.CompletedTask;
  }

  public static async Task Should_cycle_kill_ring_with_alt_y()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("first");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKeys("second");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKeys("third");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);

    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, alt: true);
    testTerminal.QueueKey(ConsoleKey.Y, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("first")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("YankPop should cycle through kill ring entries");

    await Task.CompletedTask;
  }

  public static async Task Should_append_consecutive_kills_to_same_entry()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("one two three");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.K, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("one two three")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("Consecutive kills should be combined when yanked");

    await Task.CompletedTask;
  }

  public static async Task Should_reset_kill_tracking_on_character_input()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKeys("x");
    testTerminal.QueueKey(ConsoleKey.U, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Got hello!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Got hello!")
      .ShouldBeTrue("Character input should start new kill ring entry");

    await Task.CompletedTask;
  }
}

}
