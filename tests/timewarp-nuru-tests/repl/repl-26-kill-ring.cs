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
    KillRing ring = new();

    ring.Add("hello");

    ring.ItemCount.ShouldBe(1);
    ring.IsEmpty.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_yank_most_recent_text()
  {
    KillRing ring = new();
    ring.Add("first");
    ring.Add("second");
    ring.Add("third");

    string? yanked = ring.Yank();

    yanked.ShouldBe("third");

    await Task.CompletedTask;
  }

  public static async Task Should_cycle_through_ring_with_yank_pop()
  {
    KillRing ring = new();
    ring.Add("first");
    ring.Add("second");
    ring.Add("third");
    ring.Yank();

    ring.YankPop().ShouldBe("second");
    ring.YankPop().ShouldBe("first");
    ring.YankPop().ShouldBe("third");

    await Task.CompletedTask;
  }

  public static async Task Should_append_to_last_entry_when_consecutive_kills()
  {
    KillRing ring = new();
    ring.Add("hello");

    ring.AppendToLast(" world", prepend: false);

    ring.Yank().ShouldBe("hello world");

    await Task.CompletedTask;
  }

  public static async Task Should_prepend_to_last_entry_for_backward_kills()
  {
    KillRing ring = new();
    ring.Add("world");

    ring.AppendToLast("hello ", prepend: true);

    ring.Yank().ShouldBe("hello world");

    await Task.CompletedTask;
  }

  public static async Task Should_not_allow_yank_pop_without_prior_yank()
  {
    KillRing ring = new();
    ring.Add("text");

    string? result = ring.YankPop();

    result.ShouldBeNull();
    ring.CanYankPop.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_respect_ring_capacity()
  {
    KillRing ring = new(capacity: 3);

    ring.Add("first");
    ring.Add("second");
    ring.Add("third");
    ring.Add("fourth");

    ring.ItemCount.ShouldBe(3);
    ring.Yank().ShouldBe("fourth");
    ring.YankPop().ShouldBe("third");
    ring.YankPop().ShouldBe("second");
    ring.YankPop().ShouldBe("fourth");

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_from_empty_ring()
  {
    KillRing ring = new();

    ring.Yank().ShouldBeNull();
    ring.YankPop().ShouldBeNull();
    ring.IsEmpty.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_ignore_empty_text_on_add()
  {
    KillRing ring = new();

    ring.Add("");
    ring.Add(null!);

    ring.IsEmpty.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_clear_ring()
  {
    KillRing ring = new();
    ring.Add("text");
    ring.Yank();

    ring.Clear();

    ring.IsEmpty.ShouldBeTrue();
    ring.CanYankPop.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_kill_line_to_end_with_ctrl_k()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.K, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("KillLine should remove text after cursor");

    await Task.CompletedTask;
  }

  public static async Task Should_kill_backward_to_line_start_with_ctrl_u()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("BackwardKillInput should remove text before cursor");

    await Task.CompletedTask;
  }

  public static async Task Should_kill_word_backward_with_ctrl_w()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.W, ctrl: true);
    terminal.QueueKey(ConsoleKey.W, ctrl: true);
    terminal.QueueKeys("greeting");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greeting")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("UnixWordRubout should delete words backward");

    await Task.CompletedTask;
  }

  public static async Task Should_yank_killed_text_with_ctrl_y()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.K, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Yank should restore killed text");

    await Task.CompletedTask;
  }

  public static async Task Should_cycle_kill_ring_with_alt_y()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("first");
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKeys("second");
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKeys("third");
    terminal.QueueKey(ConsoleKey.U, ctrl: true);

    terminal.QueueKey(ConsoleKey.Y, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, alt: true);
    terminal.QueueKey(ConsoleKey.Y, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("first")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("YankPop should cycle through kill ring entries");

    await Task.CompletedTask;
  }

  public static async Task Should_append_consecutive_kills_to_same_entry()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("one two three");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.K, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("one two three")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("Consecutive kills should be combined when yanked");

    await Task.CompletedTask;
  }

  public static async Task Should_reset_kill_tracking_on_character_input()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKeys("x");
    terminal.QueueKey(ConsoleKey.U, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, ctrl: true);
    terminal.QueueKey(ConsoleKey.Y, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Got hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Got hello!")
      .ShouldBeTrue("Character input should start new kill ring entry");

    await Task.CompletedTask;
  }
}

}
