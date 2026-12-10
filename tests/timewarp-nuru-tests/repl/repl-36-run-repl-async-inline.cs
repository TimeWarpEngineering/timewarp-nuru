#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins whether RunReplAsync() is intercepted when called inline, isolating bug #363 from cross-method
// tracking.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.RunReplAsyncInline
{

[TestTag("REPL")]
public class RunReplAsyncInlineTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RunReplAsyncInlineTests>();

  public static async Task Should_intercept_run_repl_async_inline()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl()
      .Build();

    await nuruApp.RunReplAsync();

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("RunReplAsync should be intercepted when called inline");
  }
}

}
