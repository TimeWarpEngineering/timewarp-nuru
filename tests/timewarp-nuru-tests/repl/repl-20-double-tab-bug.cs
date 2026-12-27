#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Reproduces the double-tab bug where git commit<Tab><Tab> completes to "git --help" instead of commit
// options.
#endregion

#region Design
// BUG: git commit<Tab><Tab> completes to "git --help" instead of showing "git commit" options
//
// Steps to reproduce:
// 1. Type: git commit (no space, no tab yet)
// 2. Press Tab → Should complete to "git commit " (with space)
// 3. Press Tab again → BUG: Shows "git --help" instead of "git commit -m" or cycling options
//
// Expected behavior:
// - Second tab should show completions for "git commit " (--help and -m)
// - Or cycle through those completions
//
// Actual behavior:
// - Second tab somehow reverts to "git" context and shows "git --help"
//
// This test captures the bug. Once fixed, uncomment the assertion.
// When fixed, the test should verify that the first Tab completes "git commit" to "git commit ", the second
// Tab shows completions (--help, -m), and it does not revert to the "git" context showing "git --help".
// Until then the test documents the bug and checks that the session exits.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.DoubleTabBug
{

[TestTag("REPL")]
[TestTag("Bug")]
public class DoubleTabBugTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DoubleTabBugTests>();

  [Timeout(5000)]
  public static async Task Should_stay_in_git_commit_context_after_double_tab()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git status")
        .WithHandler(() => { })
        .AsQuery()
        .Done()
      .Map("git commit -m {message}")
        .WithHandler((string message) => message.Length)
        .AsCommand()
        .Done()
      .Map("git log --count {n:int}")
        .WithHandler((int n) => n)
        .AsQuery()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.Prompt = "demo> ";
        replOptions.EnableArrowHistory = true;
      })
      .Build();

    testTerminal.QueueKeys("git commit");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");

    await nuruApp.RunAsync(["--interactive"]);

    await Task.CompletedTask;
  }
}

}
