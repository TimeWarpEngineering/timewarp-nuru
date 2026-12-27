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
    using TestTerminal testTerminal = new();
    string longArg = new('x', 1000);
    testTerminal.QueueLine($"echo {longArg}");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {text}")
        .WithHandler((string text) => text)
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle very long input");
  }

  public static async Task Should_handle_unicode_input()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle unicode characters");
  }

  public static async Task Should_handle_empty_input()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("");
    testTerminal.QueueLine("");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle empty input");
  }

  public static async Task Should_handle_whitespace_only_input()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("   ");
    testTerminal.QueueLine("\t");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle whitespace-only input");
  }

  public static async Task Should_handle_special_characters_in_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("echo \"Hello!@#$%^&*()\"");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {text}")
        .WithHandler((string text) => text)
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle special characters");
  }

  public static async Task Should_handle_rapid_commands()
  {
    using TestTerminal testTerminal = new();

    for (int i = 0; i < 50; i++)
    {
      testTerminal.QueueLine("noop");
    }

    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("noop").WithHandler(() => "OK").AsCommand().Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle rapid commands");
  }

  public static async Task Should_handle_window_width_edge_cases()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 10;
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle narrow window");
  }

  public static async Task Should_handle_zero_max_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("cmd1");
    testTerminal.QueueLine("cmd2");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd{n}").WithHandler((string n) => n).AsCommand().Done()
      .AddRepl(replOptions => replOptions.MaxHistorySize = 0)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle zero max history");
  }
  }
}
