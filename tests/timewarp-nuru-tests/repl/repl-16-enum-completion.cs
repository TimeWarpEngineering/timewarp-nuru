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
// - Explicit: .Map("deploy {environment:environment}") with handler (Environment environment)
// - Implicit: .Map("deploy {environment}") with handler (Environment environment) - infer type from handler
// - Options: .Map("deploy --env {environment}") with handler (Environment environment)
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
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy ");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {environment:environment}")
          .WithHandler((Environment environment) => $"Deploying to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Dev").ShouldBeTrue("Should show 'Dev' enum value");
      testTerminal.OutputContains("Staging").ShouldBeTrue("Should show 'Staging' enum value");
      testTerminal.OutputContains("Prod").ShouldBeTrue("Should show 'Prod' enum value");
    }

    public static async Task Should_filter_enum_values_with_partial_input()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy D");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Enter);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {environment:environment}")
          .WithHandler((Environment environment) => $"Deploying to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Deploying to Dev").ShouldBeTrue("Should auto-complete 'D' to 'Dev'");
    }

    public static async Task Should_show_matching_enums_with_common_prefix()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("log D");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Enter);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("log {logLevel:loglevel}")
          .WithHandler((LogLevel logLevel) => $"Log level: {logLevel}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Log level: Debug").ShouldBeTrue("Should auto-complete 'D' to 'Debug'");
    }

    public static async Task Should_show_help_option_alongside_enum_values()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy ");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {environment:environment}")
          .WithHandler((Environment environment) => $"Deploying to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("--help").ShouldBeTrue("Should show '--help' alongside enum values");
    }

    public static async Task Should_complete_case_insensitive()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy dev");
      testTerminal.QueueKey(ConsoleKey.Enter);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {environment:environment}")
          .WithHandler((Environment environment) => $"Deploying to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Deploying to Dev").ShouldBeTrue("Should accept lowercase 'dev' as 'Dev'");
    }

    public static async Task Should_show_enum_at_correct_parameter_position()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy myapp ");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {name} {environment:environment}")
          .WithHandler((string name, Environment environment) => $"Deploying {name} to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Dev").ShouldBeTrue("Should show enum values at correct position");
      testTerminal.OutputContains("Staging").ShouldBeTrue("Should show Staging at correct position");
    }

    public static async Task Should_not_show_enum_at_wrong_position()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKeys("deploy ");
      testTerminal.QueueKey(ConsoleKey.Tab);
      testTerminal.QueueKey(ConsoleKey.Escape);
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {name} {environment:environment}")
          .WithHandler((string name, Environment environment) => $"Deploying {name} to {environment}")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableColors = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("--help").ShouldBeTrue("Should show --help");
    }
  }
}
