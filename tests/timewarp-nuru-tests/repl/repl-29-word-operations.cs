#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine word operations in the REPL: case conversion and character transposition.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.WordOperations
{

[TestTag("REPL")]
public class WordOperationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WordOperationTests>();

  public static async Task Should_upcase_word_from_cursor_to_end()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.U, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("HELLO world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord should convert word to uppercase");

    await Task.CompletedTask;
  }

  public static async Task Should_upcase_from_middle_of_word()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.U, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("heLLO")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord should convert from cursor to end of word");

    await Task.CompletedTask;
  }

  public static async Task Should_downcase_word_from_cursor_to_end()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("HELLO WORLD");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.L, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello WORLD")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("DowncaseWord should convert word to lowercase");

    await Task.CompletedTask;
  }

  public static async Task Should_downcase_from_middle_of_word()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("HELLO");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.L, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("HEllo")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("DowncaseWord should convert from cursor to end of word");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_word_from_cursor()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.C, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("Hello world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should capitalize first char, lowercase rest");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_uppercase_word()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("HELLO");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.C, alt: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("Hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should handle all-caps words");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_characters_at_cursor()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("teh");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.T, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("the")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters should transpose characters");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_at_end_of_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("teh");
    terminal.QueueKey(ConsoleKey.T, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("the")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters at end should swap last two chars");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_at_beginning_of_line()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("eth");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.T, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("teh")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters at beginning should swap first two chars");

    await Task.CompletedTask;
  }
}

}
