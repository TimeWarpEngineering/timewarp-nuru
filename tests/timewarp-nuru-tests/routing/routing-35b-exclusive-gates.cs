#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Verify gate ownership across nested calls to different apps.
#endregion

#region Design
// A cancelled token makes an attempt to reacquire the first app's gate fail immediately.
// Reusing the child context after the call checks that inherited ownership expires.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.CallContext
{

[TestTag("Routing")]
[TestTag("Concurrency")]
public class ExclusiveGateTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExclusiveGateTests>();

  private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

  public static async Task Should_inherit_only_the_exclusive_gates_held_by_the_parent_call()
  {
    using TestTerminal testTerminal = new();
    NuruApp firstNuruApp = new(testTerminal);
    NuruApp secondNuruApp = new(testTerminal);
    NuruCallContext outerNuruCallContext = new(testTerminal);
    NuruCallContext childNuruCallContext = new(testTerminal);
    CancellationToken cancelledCancellationToken = new(canceled: true);

    firstNuruApp.RouteExecutor = async (_, _, cancellationToken) =>
    {
      await using NuruExclusiveLease firstNuruExclusiveLease = await NuruExclusiveLease.EnterAsync(firstNuruApp, cancellationToken);
      return await secondNuruApp.ExecuteAsync([], childNuruCallContext, cancellationToken);
    };
    secondNuruApp.RouteExecutor = async (_, _, cancellationToken) =>
    {
      await using NuruExclusiveLease secondNuruExclusiveLease = await NuruExclusiveLease.EnterAsync(secondNuruApp, cancellationToken);
      secondNuruExclusiveLease.ShouldNotBe(NuruExclusiveLease.EmptyNuruExclusiveLease);
      await using NuruExclusiveLease nestedNuruExclusiveLease = await NuruExclusiveLease.EnterAsync(firstNuruApp, cancelledCancellationToken);
      nestedNuruExclusiveLease.ShouldBe(NuruExclusiveLease.EmptyNuruExclusiveLease);
      return 0;
    };

    (await firstNuruApp.ExecuteAsync([], outerNuruCallContext).WaitAsync(Limit)).ShouldBe(0);
    await using NuruExclusiveLease reusedNuruExclusiveLease =
      await NuruExclusiveLease.EnterAsync(firstNuruApp, childNuruCallContext, CancellationToken.None).WaitAsync(Limit);
    reusedNuruExclusiveLease.ShouldNotBe(NuruExclusiveLease.EmptyNuruExclusiveLease);
  }
}
}
