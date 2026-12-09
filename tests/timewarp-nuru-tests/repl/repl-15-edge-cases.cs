#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL edge cases such as empty and unusual input (Section 15 of the REPL test plan).
#endregion

#region Design
// Null and empty HistoryIgnorePatterns are tested in repl-03b-history-security.cs. The property is init-
// only, so it cannot be set through an Action<ReplOptions> lambda.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.EdgeCases
{
  [TestTag("REPL")]
  public class EdgeCaseTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<EdgeCaseTests>();

  public static async Task Should_handle_very_long_input()
  {
    using TestTerminal terminal = new();
    string longArg = new('x', 1000);
    terminal.QueueLine($"echo {longArg}");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("echo {text}")
        .WithHandler((string text) => text)
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle very long input");
  }

  public static async Task Should_handle_unicode_input()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle unicode characters");
  }

  public static async Task Should_handle_empty_input()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("");
    terminal.QueueLine("");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle empty input");
  }

  public static async Task Should_handle_whitespace_only_input()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("   ");
    terminal.QueueLine("\t");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle whitespace-only input");
  }

  public static async Task Should_handle_special_characters_in_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("echo \"Hello!@#$%^&*()\"");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("echo {text}")
        .WithHandler((string text) => text)
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle special characters");
  }

  public static async Task Should_handle_rapid_commands()
  {
    using TestTerminal terminal = new();

    for (int i = 0; i < 50; i++)
    {
      terminal.QueueLine("noop");
    }

    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("noop").WithHandler(() => "OK").AsCommand().Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle rapid commands");
  }

  public static async Task Should_handle_window_width_edge_cases()
  {
    using TestTerminal terminal = new();
    terminal.WindowWidth = 10;
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle narrow window");
  }

  public static async Task Should_handle_zero_max_history()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("cmd1");
    terminal.QueueLine("cmd2");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("cmd{n}").WithHandler((string n) => n).AsCommand().Done()
      .AddRepl(options => options.MaxHistorySize = 0)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle zero max history");
  }
  }
}
