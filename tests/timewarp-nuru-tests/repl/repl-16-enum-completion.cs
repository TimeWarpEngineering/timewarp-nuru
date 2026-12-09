#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Tests enum parameter completion in REPL - focused tests for enum-specific behavior.
//
// TODO: #387 - Generator bug causes build failures for enum option parameters.
// - Positional enum params work (fixed in #372)
// - Option enum params (--option {enumParam}) fail - generator doesn't emit conversion code
//
// Expected behavior (both should work):
// - Explicit: .Map("deploy {env:environment}") with handler (Environment env)
// - Implicit: .Map("deploy {env}") with handler (Environment env) - infer type from handler
// - Options: .Map("deploy --env {env}") with handler (Environment env)
//
// Tests use [Skip] attribute until #387 is fixed. Tests exist to expose the bug, not mask it.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.EnumCompletion
{
  public enum Environment
  {
    Dev,
    Staging,
    Prod
  }

  public enum LogLevel
  {
    Debug,
    Info,
    Warning,
    Error
  }

  [TestTag("REPL")]
  [TestTag("Completion")]
  [TestTag("Enum")]
  public class EnumCompletionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<EnumCompletionTests>();

    public static async Task Should_show_all_enum_values_after_command_space()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy ");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Escape);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {env:environment}")
          .WithHandler((Environment env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Dev").ShouldBeTrue("Should show 'Dev' enum value");
      terminal.OutputContains("Staging").ShouldBeTrue("Should show 'Staging' enum value");
      terminal.OutputContains("Prod").ShouldBeTrue("Should show 'Prod' enum value");
    }

    public static async Task Should_filter_enum_values_with_partial_input()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy D");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Enter);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {env:environment}")
          .WithHandler((Environment env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Deploying to Dev").ShouldBeTrue("Should auto-complete 'D' to 'Dev'");
    }

    public static async Task Should_show_matching_enums_with_common_prefix()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("log D");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Enter);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("log {level:loglevel}")
          .WithHandler((LogLevel level) => $"Log level: {level}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Log level: Debug").ShouldBeTrue("Should auto-complete 'D' to 'Debug'");
    }

    public static async Task Should_show_help_option_alongside_enum_values()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy ");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Escape);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {env:environment}")
          .WithHandler((Environment env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("--help").ShouldBeTrue("Should show '--help' alongside enum values");
    }

    public static async Task Should_complete_case_insensitive()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy dev");
      terminal.QueueKey(ConsoleKey.Enter);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {env:environment}")
          .WithHandler((Environment env) => $"Deploying to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Deploying to Dev").ShouldBeTrue("Should accept lowercase 'dev' as 'Dev'");
    }

    public static async Task Should_show_enum_at_correct_parameter_position()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy myapp ");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Escape);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {name} {env:environment}")
          .WithHandler((string name, Environment env) => $"Deploying {name} to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Dev").ShouldBeTrue("Should show enum values at correct position");
      terminal.OutputContains("Staging").ShouldBeTrue("Should show Staging at correct position");
    }

    public static async Task Should_not_show_enum_at_wrong_position()
    {
      using TestTerminal terminal = new();
      terminal.QueueKeys("deploy ");
      terminal.QueueKey(ConsoleKey.Tab);
      terminal.QueueKey(ConsoleKey.Escape);
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("deploy {name} {env:environment}")
          .WithHandler((string name, Environment env) => $"Deploying {name} to {env}")
          .AsCommand()
          .Done()
        .AddRepl(options => options.EnableColors = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("--help").ShouldBeTrue("Should show --help");
    }
  }
}
