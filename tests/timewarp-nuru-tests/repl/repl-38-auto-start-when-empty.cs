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
      using TestTerminal terminal = new();
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddRepl(options => options.AutoStartWhenEmpty = true)
        .Build();

      await app.RunAsync([]);

      terminal.OutputContains("Goodbye!")
        .ShouldBeTrue("AutoStartWhenEmpty=true with no args should start REPL");
    }

    public static async Task AutoStart_disabled_no_args_unknown_command()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddRepl(options => options.AutoStartWhenEmpty = false)
        .Build();

      int exitCode = await app.RunAsync([]);

      terminal.AllOutput.Contains("Unknown command")
        .ShouldBeTrue("AutoStartWhenEmpty=false with no args should show unknown command");
      exitCode.ShouldBe(1);
    }

    public static async Task AutoStart_enabled_with_args_runs_command()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(options => options.AutoStartWhenEmpty = true)
        .Build();

      int exitCode = await app.RunAsync(["greet", "World"]);

      terminal.OutputContains("Hello, World!")
        .ShouldBeTrue("AutoStartWhenEmpty=true with args should run command, not start REPL");
      exitCode.ShouldBe(0);
    }

    public static async Task Interactive_flag_still_works()
    {
      using TestTerminal terminal = new();
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddRepl(options => options.AutoStartWhenEmpty = false)
        .Build();

      await app.RunAsync(["--interactive"]);

      terminal.OutputContains("Goodbye!")
        .ShouldBeTrue("--interactive flag should work regardless of AutoStartWhenEmpty");
    }

    public static async Task Interactive_short_flag_still_works()
    {
      using TestTerminal terminal = new();
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddRepl(options => options.AutoStartWhenEmpty = false)
        .Build();

      await app.RunAsync(["-i"]);

      terminal.OutputContains("Goodbye!")
        .ShouldBeTrue("-i flag should work regardless of AutoStartWhenEmpty");
    }

    public static async Task AutoStart_with_routes_no_args_starts_repl()
    {
      using TestTerminal terminal = new();
      terminal.QueueLine("exit");

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map("cmd1").WithHandler(() => "Command 1").AsCommand().Done()
        .Map("cmd2").WithHandler(() => "Command 2").AsCommand().Done()
        .AddRepl(options => options.AutoStartWhenEmpty = true)
        .Build();

      await app.RunAsync([]);

      terminal.OutputContains("Goodbye!")
        .ShouldBeTrue("AutoStartWhenEmpty should take precedence when no args provided");
    }

    public static async Task AutoStart_default_is_false()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddRepl()
        .Build();

      int exitCode = await app.RunAsync([]);

      terminal.AllOutput.Contains("Unknown command")
        .ShouldBeTrue("Default AutoStartWhenEmpty should be false");
      exitCode.ShouldBe(1);
    }
  }
}
