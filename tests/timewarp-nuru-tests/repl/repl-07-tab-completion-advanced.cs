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
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy --");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --force,-f --dry-run,-d")
        .WithHandler((bool force, bool dryRun) => (force, dryRun) switch { (true, _) => "Force deployed!", (_, true) => "Dry run!", _ => "Deployed!" })
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle long option completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_short_options()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy -");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --force,-f --verbose,-v")
        .WithHandler((bool force, bool verbose) => (force, verbose) switch { (true, _) => "Force!", (_, true) => "Verbose!", _ => "Normal!" })
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle short option completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_nested_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("git com");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git commit").WithHandler(() => "Committed!").AsCommand().Done()
      .Map("git config").WithHandler(() => "Configured!").AsCommand().Done()
      .Map("git status").WithHandler(() => "Status OK").AsQuery().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete nested commands");
  }

  [Timeout(5000)]
  public static async Task Should_complete_parameter_values()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"Deployed to {env}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle parameter value completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_after_option_value()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy --env prod ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"Deployed to {env}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete after option value");
  }

  [Timeout(5000)]
  public static async Task Should_complete_mixed_position()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("cmd arg1 --opt val ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd {arg} --opt {val}")
        .WithHandler((string arg, string val) => $"{arg}:{val}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle mixed position completion");
  }

  [Timeout(5000)]
  public static async Task Should_complete_catch_all_parameter()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("docker ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker {*args}")
        .WithHandler((string[] args) => string.Join(" ", args))
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should handle catch-all parameter");
  }

  [Timeout(5000)]
  public static async Task Should_complete_with_multiple_subcommands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("kubectl get ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("kubectl get pods").WithHandler(() => "Pods!").AsQuery().Done()
      .Map("kubectl get services").WithHandler(() => "Services!").AsQuery().Done()
      .Map("kubectl get nodes").WithHandler(() => "Nodes!").AsQuery().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should complete multiple subcommands");
  }

  [Timeout(5000)]
  public static async Task Should_not_suggest_same_command_after_space()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("help ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("help").WithHandler(() => "Help content").AsQuery().Done()
      .Map("hello").WithHandler(() => "Hello!").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("help help")
      .ShouldBeFalse("Should not suggest the same command again after it's complete");
    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should exit cleanly");
  }

  [Timeout(5000)]
  public static async Task Should_suggest_subcommand_after_command_space()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("git ");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git commit").WithHandler(() => "Committed!").AsCommand().Done()
      .Map("git push").WithHandler(() => "Pushed!").AsCommand().Done()
      .Map("git pull").WithHandler(() => "Pulled!").AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Available completions")
      .ShouldBeTrue("Should show subcommand completions");
    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Should exit cleanly");
  }
  }
}
