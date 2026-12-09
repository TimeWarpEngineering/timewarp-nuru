#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the REPL prompt display when EnableArrowHistory is false (bug fix verification).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.PromptDisplay
{

[TestTag("REPL")]
public class PromptDisplayTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PromptDisplayTests>();

  public static async Task Should_display_prompt_when_arrow_history_disabled()
  {
    using TestTerminal terminal = new("hello\nexit\n");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(options =>
      {
        options.EnableArrowHistory = false;
        options.Prompt = "test> ";
        options.EnableColors = false;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("test> ")
      .ShouldBeTrue("Prompt should be displayed when EnableArrowHistory = false");
  }

  public static async Task Should_display_colored_prompt_when_colors_enabled()
  {
    using TestTerminal terminal = new("hello\nexit\n");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(options =>
      {
        options.EnableArrowHistory = false;
        options.Prompt = "app> ";
        options.EnableColors = true;
        options.PromptColor = AnsiColors.Green;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("app> ")
      .ShouldBeTrue("Prompt should be displayed with colors when EnableArrowHistory = false");

    terminal.OutputContains(AnsiColors.Green)
      .ShouldBeTrue("Prompt should include color codes when EnableColors = true");
  }

  public static async Task Should_display_prompt_without_colors_when_colors_disabled()
  {
    using TestTerminal terminal = new("hello\nexit\n");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(options =>
      {
        options.EnableArrowHistory = false;
        options.Prompt = "plain> ";
        options.EnableColors = false;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("plain> ")
      .ShouldBeTrue("Prompt should be displayed without colors");

    terminal.OutputContains(AnsiColors.Green)
      .ShouldBeFalse("Prompt should not include color codes when EnableColors = false");
  }

  public static async Task Should_display_custom_prompt()
  {
    using TestTerminal terminal = new("status\nexit\n");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status")
        .WithHandler(() => "Running")
        .AsQuery()
        .Done()
      .AddRepl(options =>
      {
        options.EnableArrowHistory = false;
        options.Prompt = "my-app $ ";
        options.EnableColors = false;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("my-app $ ")
      .ShouldBeTrue("Custom prompt should be displayed");
  }

  public static async Task Should_display_prompt_for_each_command()
  {
    using TestTerminal terminal = new("hello\nworld\nexit\n");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .Map("world")
        .WithHandler(() => "World!")
        .AsQuery()
        .Done()
      .AddRepl(options =>
      {
        options.EnableArrowHistory = false;
        options.Prompt = "> ";
        options.EnableColors = false;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    int promptCount = terminal.Output.Split("> ").Length - 1;
    (promptCount >= 3)
      .ShouldBeTrue($"Prompt should appear multiple times, but appeared {promptCount} times");
  }
}

}
