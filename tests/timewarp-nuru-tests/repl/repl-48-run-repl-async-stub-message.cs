#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that the non-intercepted RunReplAsync stub tells the caller to enable the source generator.
#endregion

#region Design
// A method group conversion is not an invocation, so it is never intercepted.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.RunReplAsyncStubMessage
{

[TestTag("REPL")]
public class RunReplAsyncStubMessageTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RunReplAsyncStubMessageTests>();

  public static async Task Should_tell_caller_to_enable_source_generator()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Build();

    Func<CancellationToken, Task> runRepl = nuruApp.RunReplAsync;

    InvalidOperationException invalidOperationException =
      await Should.ThrowAsync<InvalidOperationException>(() => runRepl(CancellationToken.None));

    invalidOperationException.Message.ShouldBe(
      "RunReplAsync was not intercepted. Ensure AddRepl() is called and the source generator is enabled.");
    invalidOperationException.Message.ShouldNotContain("not enabled");
  }
}

}
