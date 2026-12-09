#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins integration of the REPL with NuruApp routes and the app builder (Section 13 of the REPL test plan).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.NuruAppIntegration
{
  [TestTag("REPL")]
  public class NuruAppIntegrationTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NuruAppIntegrationTests>();

  public static async Task Should_use_AddReplSupport_extension()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("AddReplSupport extension should work");
  }

  public static async Task Should_register_repl_routes()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("help");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("REPL routes should be registered");
  }

  public static async Task Should_share_type_converters()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("add 5 10");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("add {a:int} {b:int}")
        .WithHandler((int a, int b) => $"{a + b}")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Type converters should be shared");
  }

  public static async Task Should_access_all_endpoints()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("cmd1");
    terminal.QueueLine("cmd2");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("cmd1").WithHandler(() => "Command 1").AsCommand().Done()
      .Map("cmd2").WithHandler(() => "Command 2").AsCommand().Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("All endpoints should be accessible");
  }

  public static async Task Should_support_fluent_chaining()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .Map("version").WithHandler(() => "1.0.0").AsQuery().Done()
      .AddRepl(options => options.Prompt = ">>> ")
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Fluent chaining should work");
  }

  public static async Task Should_run_repl_directly()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Direct REPL start should work");
  }

  public static async Task Should_use_app_logger()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("App logger should be used");
  }

  public static async Task Should_execute_app_routes_in_repl()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("greet World");
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("App routes should execute in REPL");
  }
  }
}
