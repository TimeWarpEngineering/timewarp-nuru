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
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.WelcomeMessage = "Welcome to My App!")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Welcome to My App!")
      .ShouldBeTrue("Welcome message should be displayed");
  }

  public static async Task Should_display_goodbye_message()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.GoodbyeMessage = "Farewell!")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Farewell!")
      .ShouldBeTrue("Goodbye message should be displayed");
  }

  public static async Task Should_use_custom_prompt()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.Prompt = ">>> ")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains(">>>")
      .ShouldBeTrue("Custom prompt should be used");
  }

  public static async Task Should_show_exit_code_when_enabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(options => options.ShowExitCode = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Exit code:")
      .ShouldBeTrue("Exit code should be shown when enabled");
  }

  public static async Task Should_hide_exit_code_when_disabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(options => options.ShowExitCode = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Exit code:")
      .ShouldBeFalse("Exit code should NOT be shown when disabled");
  }

  public static async Task Should_show_timing_when_enabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(options => options.ShowTiming = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ms)")
      .ShouldBeTrue("Timing should be shown when enabled");
  }

  public static async Task Should_hide_timing_when_disabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("status");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(options => options.ShowTiming = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ms)")
      .ShouldBeFalse("Timing should NOT be shown when disabled");
  }

  public static async Task Should_use_colors_when_enabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.EnableColors = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("\x1b[")
      .ShouldBeTrue("Colors should be enabled");
  }

  public static async Task Should_not_use_colors_when_disabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("\x1b[")
      .ShouldBeFalse("Colors should NOT be used when disabled");
  }
  }
}
