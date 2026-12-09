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
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Build();

    Func<CancellationToken, Task> runRepl = app.RunReplAsync;

    InvalidOperationException exception =
      await Should.ThrowAsync<InvalidOperationException>(() => runRepl(CancellationToken.None));

    exception.Message.ShouldBe(
      "RunReplAsync was not intercepted. Ensure AddRepl() is called and the source generator is enabled.");
    exception.Message.ShouldNotContain("not enabled");
  }
}

}
