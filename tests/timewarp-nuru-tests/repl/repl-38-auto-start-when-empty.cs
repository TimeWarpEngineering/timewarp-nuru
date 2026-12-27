#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the AutoStartWhenEmpty REPL feature: start the REPL when no arguments are given (task 373).
#endregion

#region Design
// "Unknown command" is written to stderr, so tests that expect it check AllOutput.
// The --interactive and -i flags start the REPL regardless of the AutoStartWhenEmpty setting. The default
// for AutoStartWhenEmpty is false.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.AutoStartWhenEmpty
{
  [TestTag("REPL")]
  public class AutoStartWhenEmptyTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<AutoStartWhenEmptyTests>();

    public static async Task AutoStart_enabled_no_args_starts_repl()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = true)
        .Build();

      await nuruApp.RunAsync([]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("AutoStartWhenEmpty=true with no args should start REPL");
    }

    public static async Task AutoStart_disabled_no_args_unknown_command()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = false)
        .Build();

      int exitCode = await nuruApp.RunAsync([]);

      testTerminal.AllOutput.Contains("Unknown command")
        .ShouldBeTrue("AutoStartWhenEmpty=false with no args should show unknown command");
      exitCode.ShouldBe(1);
    }

    public static async Task AutoStart_enabled_with_args_runs_command()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = true)
        .Build();

      int exitCode = await nuruApp.RunAsync(["greet", "World"]);

      testTerminal.OutputContains("Hello, World!")
        .ShouldBeTrue("AutoStartWhenEmpty=true with args should run command, not start REPL");
      exitCode.ShouldBe(0);
    }

    public static async Task Interactive_flag_still_works()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = false)
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("--interactive flag should work regardless of AutoStartWhenEmpty");
    }

    public static async Task Interactive_short_flag_still_works()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = false)
        .Build();

      await nuruApp.RunAsync(["-i"]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("-i flag should work regardless of AutoStartWhenEmpty");
    }

    public static async Task AutoStart_with_routes_no_args_starts_repl()
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("cmd1").WithHandler(() => "Command 1").AsCommand().Done()
        .Map("cmd2").WithHandler(() => "Command 2").AsCommand().Done()
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = true)
        .Build();

      await nuruApp.RunAsync([]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("AutoStartWhenEmpty should take precedence when no args provided");
    }

    public static async Task AutoStart_default_is_false()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl()
        .Build();

      int exitCode = await nuruApp.RunAsync([]);

      testTerminal.AllOutput.Contains("Unknown command")
        .ShouldBeTrue("Default AutoStartWhenEmpty should be false");
      exitCode.ShouldBe(1);
    }
  }
}
