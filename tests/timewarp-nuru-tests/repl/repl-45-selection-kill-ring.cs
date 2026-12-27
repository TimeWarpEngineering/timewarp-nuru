#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Check REPL-local cut and copy and leave system paste to the terminal.
#endregion

#region Design
// Exercise selection and yank through TestTerminal. The catalog covers every built-in profile.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.SelectionKillRing
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("KillRing")]
public class SelectionKillRingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SelectionKillRingTests>();

  public static async Task Cut_then_yank_inserts_at_cursor()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKeys("echo ");
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo hello")
        .WithHandler(() => "YANK-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("YANK-OK")
      .ShouldBeTrue("Ctrl+X then type then Ctrl+Y must insert the cut text at the cursor");
  }

  public static async Task Copy_preserves_input_and_yank_inserts_a_second_copy()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.C, ctrl: true);
    testTerminal.QueueKeys(" ");
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo echo")
        .WithHandler(() => "COPY-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("COPY-OK").ShouldBeTrue();
  }

  public static Task Built_in_profiles_leave_control_v_unbound()
  {
    foreach (string profile in KeyBindingCatalog.ProfileNames)
      KeyBindingCatalog.List(profile, key: "Ctrl+v").ShouldBeEmpty();

    return Task.CompletedTask;
  }

  public static async Task Multiline_cut_then_yank_executes_as_one_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true, shift: true);
    testTerminal.QueueKey(ConsoleKey.X, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Y, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo hello")
        .WithHandler(() => "YANK-MULTILINE-OK")
        .AsQuery()
        .Done()
      .AddRepl(replOptions => { replOptions.EnableColors = false; replOptions.PersistHistory = false; })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("YANK-MULTILINE-OK")
      .ShouldBeTrue("Yanking Shift+Enter multiline text must execute as one command");
  }
}

}
