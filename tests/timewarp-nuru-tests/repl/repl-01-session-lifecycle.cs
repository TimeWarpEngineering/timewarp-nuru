#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL session lifecycle: start, prompt loop, exit commands and clean shutdown.
#endregion

#region Design
// Command output goes through IConsole, but session control goes through ITerminal. The tests verify that
// the session continued by checking the goodbye message shown via the terminal.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.SessionLifecycle
{
  [TestTag("REPL")]
  public class SessionLifecycleTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SessionLifecycleTests>();

  public static async Task Should_start_session_and_display_welcome_message()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunReplAsync();

    terminal.OutputContains("TimeWarp.Nuru REPL Mode")
      .ShouldBeTrue("Welcome message should be displayed");
    terminal.OutputContains("Type 'help' for commands")
      .ShouldBeTrue("Help hint should be in welcome message");
  }

  public static async Task Should_display_custom_welcome_message()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.WelcomeMessage = "Custom Welcome!")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Custom Welcome!")
      .ShouldBeTrue("Custom welcome message should be displayed");
  }

  public static async Task Should_exit_cleanly_via_exit_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Goodbye message should be displayed on exit");
  }

  public static async Task Should_exit_via_quit_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("quit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Goodbye message should be displayed on quit");
  }

  public static async Task Should_exit_via_q_shortcut()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("q");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Goodbye message should be displayed on q");
  }

  public static async Task Should_display_custom_goodbye_message()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options => options.GoodbyeMessage = "See you later!")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("See you later!")
      .ShouldBeTrue("Custom goodbye message should be displayed");
  }

  public static async Task Should_execute_command_and_continue()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should continue after command and exit cleanly");
  }

  public static async Task Should_execute_multiple_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet Alice");
    terminal.QueueLine("greet Bob");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should execute multiple commands and exit cleanly");
  }

  public static async Task Should_show_timing_when_enabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet World");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.ShowTiming = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ms)")
      .ShouldBeTrue("Timing information should be displayed when enabled");
  }

  public static async Task Should_not_show_timing_when_disabled()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet World");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.ShowTiming = false)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("ms)")
      .ShouldBeFalse("Timing information should NOT be displayed when disabled");
  }

  public static async Task Should_show_help_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("help");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should process help and exit cleanly");
  }
  }
}
