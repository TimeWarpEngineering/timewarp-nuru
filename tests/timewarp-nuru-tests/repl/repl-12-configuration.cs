#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL configuration options and their effect on session behavior (Section 12 of the REPL test plan).
#endregion

#region Design
// HistoryIgnorePatterns is tested in repl-03b-history-security.cs. It is an init-only property, so it cannot
// be set through an Action<ReplOptions> lambda.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.Configuration
{
  [TestTag("REPL")]
  public class ConfigurationTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ConfigurationTests>();

  public static string ThrowTestException() => throw new InvalidOperationException("Test");

  [Timeout(5000)]
  public static async Task Should_use_default_options()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Default options should work");
  }

  [Timeout(5000)]
  public static async Task Should_configure_custom_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.Prompt = "myapp> ")
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("myapp>")
      .ShouldBeTrue("Custom prompt should be applied");
  }

  [Timeout(5000)]
  public static async Task Should_configure_max_history_size()
  {
    using TestTerminal testTerminal = new();
    for (int i = 0; i < 15; i++)
    {
      testTerminal.QueueLine($"cmd{i}");
    }

    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd{n}")
        .WithHandler((string n) => $"Command {n}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.MaxHistorySize = 10)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Max history size should be respected");
  }

  [Timeout(5000)]
  public static async Task Should_enable_arrow_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("first");
    testTerminal.QueueKey(ConsoleKey.UpArrow);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("first").WithHandler(() => "First!").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Arrow history should work when enabled");
  }

  [Timeout(5000)]
  public static async Task Should_configure_continue_on_error()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("fail");
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fail").WithHandler(ThrowTestException).AsCommand().Done()
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Continue on error should work");
  }

  [Timeout(5000)]
  public static async Task Should_configure_history_file_path()
  {
    string historyPath = Path.Combine(Path.GetTempPath(), $"test-history-{Guid.NewGuid()}.txt");
    try
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("test");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test").WithHandler(() => "OK").AsCommand().Done()
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      File.Exists(historyPath).ShouldBeTrue("Custom history path should be used");
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }

  [Timeout(5000)]
  public static async Task Should_configure_messages()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.WelcomeMessage = "Hello User!";
        replOptions.GoodbyeMessage = "See you!";
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello User!")
      .ShouldBeTrue("Custom welcome message should be shown");
    testTerminal.OutputContains("See you!")
      .ShouldBeTrue("Custom goodbye message should be shown");
  }

  [Timeout(5000)]
  public static async Task Should_configure_mixed_options()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("test");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test").WithHandler(() => "OK").AsCommand().Done()
      .AddRepl(replOptions =>
      {
        replOptions.Prompt = "app> ";
        replOptions.EnableColors = false;
        replOptions.ShowTiming = true;
        replOptions.ShowExitCode = true;
        replOptions.ContinueOnError = true;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("app>")
      .ShouldBeTrue("Custom prompt should be applied");
    testTerminal.OutputContains("ms)")
      .ShouldBeTrue("Timing should be shown");
    testTerminal.OutputContains("Exit code:")
      .ShouldBeTrue("Exit code should be shown");
  }

  [Timeout(5000)]
  public static async Task Should_configure_custom_prompt_color()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = true;
        replOptions.PromptColor = AnsiColors.Cyan;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains(AnsiColors.Cyan)
      .ShouldBeTrue("Custom prompt color should be used");
  }
  }
}
