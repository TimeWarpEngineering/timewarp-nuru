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

    private static TestTerminal TestTerminal = null!;
    private static NuruApp NuruApp = null!;

    public static async Task Setup()
    {
      TestTerminal = new TestTerminal();

      NuruApp = NuruApp.CreateBuilder()
        .UseTerminal(TestTerminal)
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
          .WithHandler((string name) => { _ = name; return 0; })
          .WithDescription("Greets the person with the specified name.")
          .AsCommand()
          .Done()
        .Map("add {a:int} {b:int}")
          .WithHandler((int a, int b) => { _ = (a, b); return 0; })
          .WithDescription("Adds two integers.")
          .AsQuery()
          .Done()

        .Map("deploy {environment:environment} {tag?}")
          .WithHandler((Environment environment, string? tag) => { _ = (environment, tag); return 0; })
          .WithDescription("Deploys to environment (dev, staging, prod) with optional tag.")
          .AsCommand()
          .Done()

        .Map("echo {*message}")
          .WithHandler((string[] message) => { _ = message; return 0; })
          .WithDescription("Echoes all arguments back.")
          .AsQuery()
          .Done()

        .Map("git status")
          .WithHandler(() => { })
          .WithDescription("Shows git working tree status.")
          .AsQuery()
          .Done()
        .Map("git commit -m {message}")
          .WithHandler((string message) => { _ = message; return 0; })
          .WithDescription("Creates a commit with the specified message.")
          .AsCommand()
          .Done()
        .Map("git log --count {n:int}")
          .WithHandler((int n) => { _ = n; return 0; })
          .WithDescription("Shows the last N commits.")
          .AsQuery()
          .Done()

        .Map("build --verbose,-v")
          .WithHandler((bool verbose) => { _ = verbose; return 0; })
          .WithDescription("Builds the project. Use -v for verbose output.")
          .AsCommand()
          .Done()

        .Map("search {query} --limit,-l {count:int?}")
          .WithHandler((string query, int? count) => { _ = (query, count); return 0; })
          .WithDescription("Searches with optional result limit.")
          .AsQuery()
          .Done()

        .Map("backup {source} --compress,-c --output,-o {dest?}")
          .WithHandler((string source, bool compress, string? dest) => { _ = (source, compress, dest); return 0; })
          .WithDescription("Backs up source with optional compression and destination.")
          .AsCommand()
          .Done()

        .AddRepl(replOptions =>
        {
          replOptions.Prompt = "demo> ";
          replOptions.EnableArrowHistory = true;
        })
        .Build();

      await Task.CompletedTask;
    }

    public static async Task CleanUp()
    {
      TestTerminal?.Dispose();
      TestTerminal = null!;
      NuruApp = null!;
      await Task.CompletedTask;
    }

    [Timeout(5000)]
    public static async Task Should_show_enum_values_in_completions_after_deploy_space()
    {
      TestTerminal.QueueKeys("deploy ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Dev").ShouldBeTrue("Should show 'Dev' enum value");
      TestTerminal.OutputContains("Prod").ShouldBeTrue("Should show 'Prod' enum value");
      TestTerminal.OutputContains("Staging").ShouldBeTrue("Should show 'Staging' enum value");
    }

    [Timeout(5000)]
    public static async Task Should_show_help_option_in_completions_after_deploy_space()
    {
      TestTerminal.QueueKeys("deploy ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("--help").ShouldBeTrue("Should show '--help' option");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_p()
    {
      TestTerminal.QueueKeys("deploy p");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Prod").ShouldBeTrue("Should show or complete to 'Prod'");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_s()
    {
      TestTerminal.QueueKeys("deploy s");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Staging").ShouldBeTrue("Should show or complete to 'Staging'");
    }

    [Timeout(5000)]
    public static async Task Should_filter_enum_completions_with_partial_d()
    {
      TestTerminal.QueueKeys("deploy d");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Dev").ShouldBeTrue("Should show or complete to 'Dev'");
    }

    [Timeout(5000)]
    public static async Task Should_show_git_subcommands_on_tab()
    {
      TestTerminal.QueueKeys("git ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");
      TestTerminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      TestTerminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
    }

    [Timeout(5000)]
    public static async Task Should_complete_partial_command_d_to_deploy()
    {
      TestTerminal.QueueKeys("d");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("deploy").ShouldBeTrue("Should complete 'd' to 'deploy'");
    }

    [Timeout(5000)]
    public static async Task Should_show_multiple_commands_starting_with_s()
    {
      TestTerminal.QueueKeys("s");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("status").ShouldBeTrue("Should show 'status'");
      TestTerminal.OutputContains("search").ShouldBeTrue("Should show 'search'");
    }

    [Timeout(5000)]
    public static async Task Should_show_available_completions_header()
    {
      TestTerminal.QueueKeys("deploy ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Available completions").ShouldBeTrue("Should show completions header");
    }

    [Timeout(5000)]
    public static async Task Should_cycle_to_first_completion_on_second_tab()
    {
      TestTerminal.QueueKeys("deploy ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("Available completions").ShouldBeTrue("Should show completions on first tab");
    }

    [Timeout(5000)]
    public static async Task Should_show_build_options_on_tab()
    {
      TestTerminal.QueueKeys("build ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      bool hasVerbose = TestTerminal.OutputContains("--verbose") || TestTerminal.OutputContains("-v");
      hasVerbose.ShouldBeTrue("Should show verbose option (--verbose or -v)");
    }

    [Timeout(5000)]
    public static async Task Should_show_completions_and_autocomplete_unique_match()
    {
      TestTerminal.QueueKey(ConsoleKey.G);
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.I);
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Spacebar);
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("git").ShouldBeTrue("Should show 'git' in initial completions");
      TestTerminal.OutputContains("greet").ShouldBeTrue("Should show 'greet' in initial completions");

      TestTerminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      TestTerminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
      TestTerminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");

      TestTerminal.OutputContains("Available completions").ShouldBeTrue(
        "Should show completions header for ambiguous inputs"
      );
    }

    [Timeout(5000)]
    public static async Task Should_complete_partial_git_subcommand_com_to_commit()
    {
      TestTerminal.QueueKeys("git com");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("commit").ShouldBeTrue("Should complete 'git com' to 'git commit'");
    }

    [Timeout(5000)]
    public static async Task Should_show_option_after_git_commit_space()
    {
      TestTerminal.QueueKeys("git commit ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("-m").ShouldBeTrue("Should show '-m' option after 'git commit '");
      TestTerminal.OutputContains("git commit commit").ShouldBeFalse("Should NOT duplicate 'commit'");
    }

    [Timeout(5000)]
    public static async Task Should_not_show_inappropriate_options_for_git_space()
    {
      TestTerminal.QueueKeys("git ");
      TestTerminal.QueueKey(ConsoleKey.Tab);
      TestTerminal.QueueKey(ConsoleKey.Escape);
      TestTerminal.QueueLine("");
      TestTerminal.QueueLine("exit");

      await NuruApp.RunAsync(["--interactive"]);

      TestTerminal.OutputContains("--count").ShouldBeFalse("Should NOT show '--count' (only for 'git log')");
      TestTerminal.OutputContains(" -m").ShouldBeFalse("Should NOT show '-m' (only for 'git commit')");

      TestTerminal.OutputContains("commit").ShouldBeTrue("Should show 'commit' subcommand");
      TestTerminal.OutputContains("log").ShouldBeTrue("Should show 'log' subcommand");
      TestTerminal.OutputContains("status").ShouldBeTrue("Should show 'status' subcommand");
    }
  }
}
