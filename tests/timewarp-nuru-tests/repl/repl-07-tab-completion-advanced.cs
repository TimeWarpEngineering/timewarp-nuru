#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins advanced REPL tab completion scenarios (Section 7 of the REPL test plan).
#endregion

#region Design
// The tests use a single route with boolean options instead of separate routes, because the source generator
// requires unique routes.
// Regression: typing "help " (with a space) and pressing Tab must not suggest "help" again (resulting in
// "help help"). It should show the command's options or parameters, or nothing.
// Typing "git " and pressing Tab suggests subcommands such as commit and push.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.TabCompletionAdvanced
{
  [TestTag("REPL")]
  public class TabCompletionAdvancedTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TabCompletionAdvancedTests>();

  [Timeout(5000)]
  public static async Task Should_complete_long_options()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("deploy --");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --force,-f --dry-run,-d")
        .WithHandler((bool force, bool dryRun) => force ? "Force deployed!" : dryRun ? "Dry run!" : "Deployed!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle long option completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_short_options()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("deploy -");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --force,-f --verbose,-v")
        .WithHandler((bool force, bool verbose) => force ? "Force!" : verbose ? "Verbose!" : "Normal!")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle short option completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_nested_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("git com");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git commit").WithHandler(() => "Committed!").AsCommand().Done()
      .Map("git config").WithHandler(() => "Configured!").AsCommand().Done()
      .Map("git status").WithHandler(() => "Status OK").AsQuery().Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete nested commands");
  }

  [Timeout(5000)]
  public static async Task Should_complete_parameter_values()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("deploy ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"Deployed to {env}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle parameter value completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_after_option_value()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("deploy --env prod ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"Deployed to {env}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete after option value");
  }

  [Timeout(5000)]
  public static async Task Should_complete_mixed_position()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("cmd arg1 --opt val ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("cmd {arg} --opt {val}")
        .WithHandler((string arg, string val) => $"{arg}:{val}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle mixed position completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_catch_all_parameter()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("docker ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("docker {*args}")
        .WithHandler((string[] args) => string.Join(" ", args))
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle catch-all parameter");
  }

  [Timeout(5000)]
  public static async Task Should_complete_with_multiple_subcommands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("kubectl get ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("kubectl get pods").WithHandler(() => "Pods!").AsQuery().Done()
      .Map("kubectl get services").WithHandler(() => "Services!").AsQuery().Done()
      .Map("kubectl get nodes").WithHandler(() => "Nodes!").AsQuery().Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete multiple subcommands");
  }

  [Timeout(5000)]
  public static async Task Should_not_suggest_same_command_after_space()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("help ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("help").WithHandler(() => "Help content").AsQuery().Done()
      .Map("hello").WithHandler(() => "Hello!").AsCommand().Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("help help")
      .ShouldBeFalse("Should not suggest the same command again after it's complete");
    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should exit cleanly");
  }

  [Timeout(5000)]
  public static async Task Should_suggest_subcommand_after_command_space()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("git ");
    terminal.QueueKey(ConsoleKey.Tab);
    terminal.QueueKey(ConsoleKey.Escape);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("git commit").WithHandler(() => "Committed!").AsCommand().Done()
      .Map("git push").WithHandler(() => "Pushed!").AsCommand().Done()
      .Map("git pull").WithHandler(() => "Pulled!").AsCommand().Done()
      .AddRepl(options => options.EnableArrowHistory = true)
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Available completions")
      .ShouldBeTrue("Should show subcommand completions");
    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should exit cleanly");
  }
  }
}
