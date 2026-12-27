#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL display and output formatting (Section 11 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.DisplayFormatting
{
  [TestTag("REPL")]
  public class DisplayFormattingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<DisplayFormattingTests>();

  public static async Task Should_display_welcome_message()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.WelcomeMessage = "Welcome to My App!")
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Welcome to My App!")
      .ShouldBeTrue("Welcome message should be displayed");
  }

  public static async Task Should_display_goodbye_message()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.GoodbyeMessage = "Farewell!")
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Farewell!")
      .ShouldBeTrue("Goodbye message should be displayed");
  }

  public static async Task Should_use_custom_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.Prompt = ">>> ")
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains(">>>")
      .ShouldBeTrue("Custom prompt should be used");
  }

  public static async Task Should_show_exit_code_when_enabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ShowExitCode = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Exit code:")
      .ShouldBeTrue("Exit code should be shown when enabled");
  }

  public static async Task Should_hide_exit_code_when_disabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ShowExitCode = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Exit code:")
      .ShouldBeFalse("Exit code should NOT be shown when disabled");
  }

  public static async Task Should_show_timing_when_enabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ShowTiming = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ms)")
      .ShouldBeTrue("Timing should be shown when enabled");
  }

  public static async Task Should_hide_timing_when_disabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ShowTiming = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ms)")
      .ShouldBeFalse("Timing should NOT be shown when disabled");
  }

  public static async Task Should_use_colors_when_enabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.EnableColors = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("\x1b[")
      .ShouldBeTrue("Colors should be enabled");
  }

  public static async Task Should_not_use_colors_when_disabled()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("\x1b[")
      .ShouldBeFalse("Colors should NOT be used when disabled");
  }
  }
}
