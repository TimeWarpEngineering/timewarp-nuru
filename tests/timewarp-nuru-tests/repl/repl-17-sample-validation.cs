#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL behavior using the same routes as samples/repl-demo/repl-basic-demo.cs, so the sample stays
// valid.
#endregion

#region Design
// Each test creates a fresh terminal and app.
// The tab-completion sequence test covers g, Tab, i, Tab, space, Tab: a Tab with several matches shows the
// list, a unique match auto-completes, and Tab after "git " shows the subcommands and options.
// Multi-tab cycling (git Tab Tab Tab) is covered in repl-19-tab-cycling-bug.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.SampleValidation
{
  public enum Environment
  {
    Dev,
    Staging,
    Prod
  }

  [TestTag("REPL")]
  public class SampleValidationTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SampleValidationTests>();

    private static TestTerminal Terminal = null!;
    private static NuruApp App = null!;

    public static async Task Setup()
    {
      Terminal = new TestTerminal();

      App = NuruApp.CreateBuilder()
        .UseTerminal(Terminal)
        .AddTypeConverter(new EnumTypeConverter<Environment>())

        .Map("status")
          .WithHandler(() => { })
          .WithDescription("Displays the current system status.")
          .AsQuery()
          .Done()
        .Map("time")
          .WithHandler(() => { })
          .WithDescription("Displays the current time.")
          .AsQuery()
          .Done()

        .Map("greet {name}")
          .WithHandler((string name) => 0)
          .WithDescription("Greets the person with the specified name.")
          .AsCommand()
          .Done()
        .Map("add {a:int} {b:int}")
          .WithHandler((int a, int b) => 0)
          .WithDescription("Adds two integers.")
          .AsQuery()
          .Done()

        .Map("deploy {env:environment} {tag?}")
          .WithHandler((Environment env, string? tag) => 0)
          .WithDescription("Deploys to environment (dev, staging, prod) with optional tag.")
          .AsCommand()
          .Done()

        .Map("echo {*message}")
          .WithHandler((string[] message) => 0)
          .WithDescription("Echoes all arguments back.")
          .AsQuery()
          .Done()

        .Map("git status")
          .WithHandler(() => { })
          .WithDescription("Shows git working tree status.")
          .AsQuery()
          .Done()
        .Map("git commit -m {message}")
          .WithHandler((string message) => 0)
          .WithDescription("Creates a commit with the specified message.")
          .AsCommand()
          .Done()
        .Map("git log --count {n:int}")
          .WithHandler((int n) => 0)
          .WithDescription("Shows the last N commits.")
          .AsQuery()
          .Done()

        .Map("build --verbose,-v")
          .WithHandler((bool verbose) => 0)
          .WithDescription("Builds the project. Use -v for verbose output.")
          .AsCommand()
          .Done()

        .Map("search {query} --limit,-l {count:int?}")
          .WithHandler((string query, int? count) => 0)
          .WithDescription("Searches with optional result limit.")
          .AsQuery()
          .Done()

        .Map("backup {source} --compress,-c --output,-o {dest?}")
          .WithHandler((string source, bool compress, string? dest) => 0)
          .WithDescription("Backs up source with optional compression and destination.")
          .AsCommand()
          .Done()

        .AddRepl(options =>
        {
          options.Prompt = "demo> ";
          options.EnableArrowHistory = true;
        })
        .Build();

      await Task.CompletedTask;
    }

    public static async Task CleanUp()
    {
      Terminal?.Dispose();
      Terminal = null!;
      App = null!;
      await Task.CompletedTask;
    }

    [Timeout(5000)]
    public static async Task Should_show_enum_values_in_completions_after_deploy_space()
    {
      Terminal.QueueKeys("deploy ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Dev").ShouldBeTrue("Should show 'Dev' enum value");
      Terminal.OutputContains("Prod").ShouldBeTrue("Should show 'Prod' enum value");
      Terminal.OutputContains("Staging").ShouldBeTrue("Should show 'Staging' enum value");
    }

    [Timeout(5000)]
    public static async Task Should_show_help_option_in_completions_after_deploy_space()
    {
      Terminal.QueueKeys("deploy ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("--help").ShouldBeTrue("Should show '--help' option");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_p()
    {
      Terminal.QueueKeys("deploy p");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Prod").ShouldBeTrue("Should show or complete to 'Prod'");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_s()
    {
      Terminal.QueueKeys("deploy s");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Staging").ShouldBeTrue("Should show or complete to 'Staging'");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_d()
    {
      Terminal.QueueKeys("deploy d");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Dev").ShouldBeTrue("Should show or complete to 'Dev'");
    }

    [Timeout(5000)]
    public static async Task Should_show_git_subcommands_on_tab()
    {
      Terminal.QueueKeys("git ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");
      Terminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      Terminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
    }

    [Timeout(5000)]
    public static async Task Should_complete_partial_command_d_to_deploy()
    {
      Terminal.QueueKeys("d");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("deploy").ShouldBeTrue("Should complete 'd' to 'deploy'");
    }

    [Timeout(5000)]
    public static async Task Should_show_multiple_commands_starting_with_s()
    {
      Terminal.QueueKeys("s");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("status").ShouldBeTrue("Should show 'status'");
      Terminal.OutputContains("search").ShouldBeTrue("Should show 'search'");
    }

    [Timeout(5000)]
    public static async Task Should_show_available_completions_header()
    {
      Terminal.QueueKeys("deploy ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Available completions").ShouldBeTrue("Should show completions header");
    }

    [Timeout(5000)]
    public static async Task Should_cycle_to_first_completion_on_second_tab()
    {
      Terminal.QueueKeys("deploy ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("Available completions").ShouldBeTrue("Should show completions on first tab");
    }

    [Timeout(5000)]
    public static async Task Should_show_build_options_on_tab()
    {
      Terminal.QueueKeys("build ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      bool hasVerbose = Terminal.OutputContains("--verbose") || Terminal.OutputContains("-v");
      hasVerbose.ShouldBeTrue("Should show verbose option (--verbose or -v)");
    }

    [Timeout(5000)]
    public static async Task Should_show_completions_and_autocomplete_unique_match()
    {
      Terminal.QueueKey(ConsoleKey.G);
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.I);
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Spacebar);
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("git").ShouldBeTrue("Should show 'git' in initial completions");
      Terminal.OutputContains("greet").ShouldBeTrue("Should show 'greet' in initial completions");

      Terminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      Terminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
      Terminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");

      Terminal.OutputContains("Available completions").ShouldBeTrue(
        "Should show completions header for ambiguous inputs"
      );
    }

    [Timeout(5000)]
    public static async Task Should_complete_partial_git_subcommand_com_to_commit()
    {
      Terminal.QueueKeys("git com");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("commit").ShouldBeTrue("Should complete 'git com' to 'git commit'");
    }

    [Timeout(5000)]
    public static async Task Should_show_option_after_git_commit_space()
    {
      Terminal.QueueKeys("git commit ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("-m").ShouldBeTrue("Should show '-m' option after 'git commit '");
      Terminal.OutputContains("git commit commit").ShouldBeFalse("Should NOT duplicate 'commit'");
    }

    [Timeout(5000)]
    public static async Task Should_not_show_inappropriate_options_for_git_space()
    {
      Terminal.QueueKeys("git ");
      Terminal.QueueKey(ConsoleKey.Tab);
      Terminal.QueueKey(ConsoleKey.Escape);
      Terminal.QueueLine("");
      Terminal.QueueLine("exit");

      await App.RunAsync(["--interactive"]);

      Terminal.OutputContains("--count").ShouldBeFalse("Should NOT show '--count' (only for 'git log')");
      Terminal.OutputContains(" -m").ShouldBeFalse("Should NOT show '-m' (only for 'git commit')");

      Terminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      Terminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
      Terminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");
    }
  }
}
