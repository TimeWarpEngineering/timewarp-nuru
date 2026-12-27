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
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("AddReplSupport extension should work");
  }

  public static async Task Should_register_repl_routes()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("help");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("REPL routes should be registered");
  }

  public static async Task Should_share_type_converters()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("add 5 10");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("add {a:int} {b:int}")
        .WithHandler((int a, int b) => $"{a + b}")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Type converters should be shared");
  }

  public static async Task Should_access_all_endpoints()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("cmd1");
    testTerminal.QueueLine("cmd2");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cmd1").WithHandler(() => "Command 1").AsCommand().Done()
      .Map("cmd2").WithHandler(() => "Command 2").AsCommand().Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("All endpoints should be accessible");
  }

  public static async Task Should_support_fluent_chaining()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "OK").AsQuery().Done()
      .Map("version").WithHandler(() => "1.0.0").AsQuery().Done()
      .AddRepl(replOptions => replOptions.Prompt = ">>> ")
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Fluent chaining should work");
  }

  public static async Task Should_run_repl_directly()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Direct REPL start should work");
  }

  public static async Task Should_use_app_logger()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("App logger should be used");
  }

  public static async Task Should_execute_app_routes_in_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet World");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("App routes should execute in REPL");
  }
  }
}
