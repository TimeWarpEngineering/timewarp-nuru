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
    using TestTerminal testTerminal = new("hello\nexit\n");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = false;
        replOptions.Prompt = "test> ";
        replOptions.EnableColors = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("test> ")
      .ShouldBeTrue("Prompt should be displayed when EnableArrowHistory = false");
  }

  public static async Task Should_display_colored_prompt_when_colors_enabled()
  {
    using TestTerminal testTerminal = new("hello\nexit\n");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = false;
        replOptions.Prompt = "app> ";
        replOptions.EnableColors = true;
        replOptions.PromptColor = AnsiColors.Green;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("app> ")
      .ShouldBeTrue("Prompt should be displayed with colors when EnableArrowHistory = false");

    testTerminal.OutputContains(AnsiColors.Green)
      .ShouldBeTrue("Prompt should include color codes when EnableColors = true");
  }

  public static async Task Should_display_prompt_without_colors_when_colors_disabled()
  {
    using TestTerminal testTerminal = new("hello\nexit\n");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello World!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = false;
        replOptions.Prompt = "plain> ";
        replOptions.EnableColors = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("plain> ")
      .ShouldBeTrue("Prompt should be displayed without colors");

    testTerminal.OutputContains(AnsiColors.Green)
      .ShouldBeFalse("Prompt should not include color codes when EnableColors = false");
  }

  public static async Task Should_display_custom_prompt()
  {
    using TestTerminal testTerminal = new("status\nexit\n");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => "Running")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = false;
        replOptions.Prompt = "my-app $ ";
        replOptions.EnableColors = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("my-app $ ")
      .ShouldBeTrue("Custom prompt should be displayed");
  }

  public static async Task Should_display_prompt_for_each_command()
  {
    using TestTerminal testTerminal = new("hello\nworld\nexit\n");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .Map("world")
        .WithHandler(() => "World!")
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableArrowHistory = false;
        replOptions.Prompt = "> ";
        replOptions.EnableColors = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    int promptCount = testTerminal.Output.Split("> ").Length - 1;
    (promptCount >= 3)
      .ShouldBeTrue($"Prompt should appear multiple times, but appeared {promptCount} times");
  }
}

}
