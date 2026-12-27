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
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.U, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("HELLO world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord should convert word to uppercase");

    await Task.CompletedTask;
  }

  public static async Task Should_upcase_from_middle_of_word()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.U, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("heLLO")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("UpcaseWord should convert from cursor to end of word");

    await Task.CompletedTask;
  }

  public static async Task Should_downcase_word_from_cursor_to_end()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("HELLO WORLD");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.L, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello WORLD")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("DowncaseWord should convert word to lowercase");

    await Task.CompletedTask;
  }

  public static async Task Should_downcase_from_middle_of_word()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("HELLO");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.L, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("HEllo")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("DowncaseWord should convert from cursor to end of word");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_word_from_cursor()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello world");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.C, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("Hello world")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should capitalize first char, lowercase rest");

    await Task.CompletedTask;
  }

  public static async Task Should_capitalize_uppercase_word()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("HELLO");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.C, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("Hello")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("CapitalizeWord should handle all-caps words");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_characters_at_cursor()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("teh");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.RightArrow);
    testTerminal.QueueKey(ConsoleKey.T, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("the")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters should transpose characters");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_at_end_of_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("teh");
    testTerminal.QueueKey(ConsoleKey.T, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("the")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters at end should swap last two chars");

    await Task.CompletedTask;
  }

  public static async Task Should_swap_at_beginning_of_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("eth");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.T, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("teh")
        .WithHandler(() => "Success!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Success!")
      .ShouldBeTrue("SwapCharacters at beginning should swap first two chars");

    await Task.CompletedTask;
  }
}

}
