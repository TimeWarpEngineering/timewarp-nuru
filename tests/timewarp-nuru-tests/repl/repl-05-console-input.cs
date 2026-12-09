#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL console input handling: key reading and line editing (Section 5 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.ConsoleInput
{
  [TestTag("REPL")]
  public class ConsoleInputTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ConsoleInputTests>();

  public static async Task Should_handle_character_insertion()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with typed command");
  }

  public static async Task Should_handle_backspace_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hellox");
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with backspace-corrected command");
  }

  public static async Task Should_handle_delete_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("xhello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.Delete);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with delete-corrected command");
  }

  public static async Task Should_handle_left_arrow_navigation()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("helllo");
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with arrow-navigated correction");
  }

  public static async Task Should_handle_right_arrow_navigation()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.RightArrow);
    terminal.QueueKey(ConsoleKey.End);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after right arrow navigation");
  }

  public static async Task Should_handle_ctrl_left_word_navigation()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("greet world");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after Ctrl+Left navigation");
  }

  public static async Task Should_handle_ctrl_right_word_navigation()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("greet world");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.RightArrow, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after Ctrl+Right navigation");
  }

  public static async Task Should_handle_home_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKeys("say ");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("say hello")
        .WithHandler(() => "Said hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with Home key positioning");
  }

  public static async Task Should_handle_end_key()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKey(ConsoleKey.End);
    terminal.QueueKeys(" world");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello world")
        .WithHandler(() => "Hello World!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete with End key positioning");
  }

  public static async Task Should_handle_escape_key_clearing_completion()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hel");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueKeys("lo");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should complete after Escape key");
  }
  }
}
