#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that the Escape key clears the current REPL line (PSReadLine RevertLine behavior).
#endregion

#region Design
// Escape clears the whole line, so text typed before it must not be executed or reported as an error, and a
// command typed after it runs normally.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.EscapeClearsLine
{

[TestTag("REPL")]
public class EscapeClearsLineTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EscapeClearsLineTests>();

  [Timeout(5000)]
  public static async Task Should_clear_line_on_escape()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => { })
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.Prompt = "demo> ";
        replOptions.EnableArrowHistory = true;
      })
      .Build();

    testTerminal.QueueKeys("asdfasdf");
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("status")
      .ShouldBeTrue("Should show 'status' command in output");

    testTerminal.OutputContains("No matching command found")
      .ShouldBeFalse("Should NOT show error since 'asdfasdf' was cleared by Escape");

    testTerminal.OutputContains("asdfasdfstatus")
      .ShouldBeFalse("Should NOT have concatenated the cleared text with new input");
  }

  [Timeout(5000)]
  public static async Task Should_clear_partial_command_on_escape()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => { })
        .AsQuery()
        .Done()
      .Map("start")
        .WithHandler(() => { })
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.Prompt = "> ";
        replOptions.EnableArrowHistory = true;
      })
      .Build();

    testTerminal.QueueKeys("sta");
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("status")
      .ShouldBeTrue("Should show 'status' command in output");

    testTerminal.OutputContains("No matching command found")
      .ShouldBeFalse("Should NOT show error since 'sta' was cleared by Escape");
  }

  [Timeout(5000)]
  public static async Task Should_clear_line_during_tab_completion()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => { })
        .AsQuery()
        .Done()
      .Map("start")
        .WithHandler(() => { })
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.Prompt = "> ";
        replOptions.EnableArrowHistory = true;
      })
      .Build();

    testTerminal.QueueKeys("s");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("status");
    testTerminal.QueueLine("exit");

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Available completions")
      .ShouldBeTrue("Should have shown completions for 's'");

    testTerminal.OutputContains("status")
      .ShouldBeTrue("Should execute 'status' after Escape cleared both input and completions");

    testTerminal.OutputContains("No matching command found")
      .ShouldBeFalse("Should NOT show error after Escape");
  }
}

}
