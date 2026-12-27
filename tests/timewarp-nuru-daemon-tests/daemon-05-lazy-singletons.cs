#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj

#region Purpose
// Pins that source-generated DI builds a singleton on first read (task 508-007): forwarded calls, built-
// ins, and parse errors construct no user singleton, and a local route builds only what its handler and
// behaviors read.
#endregion

#region Design
// A counting singleton stands in for warm state (a loaded Roslyn workspace) and records its constructions.
// A singleton only another route reads is never built.
// A value that fails conversion ("abc" for an int) fails before the handler or forwarder runs.
// The fake forwarder answers every offered route as the server would.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.LazySingletons
{
using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Nuru.Daemon;

public interface ILsWarmState
{
  int Measure(string word);
}

public sealed class LsWarmState : ILsWarmState
{
  private static int ConstructedCount;

  public LsWarmState()
  {
    Interlocked.Increment(ref ConstructedCount);
  }

  public static int Constructed => Volatile.Read(ref ConstructedCount);

  public static void Reset() => Volatile.Write(ref ConstructedCount, 0);

  public int Bias { get; init; }

  public int Measure(string word) => (word ?? "").Length + Bias;
}

public interface ILsSharedState
{
  int Id { get; }
}

public sealed class LsSharedState : ILsSharedState
{
  private static int ConstructedCount;

  public LsSharedState()
  {
    Id = Interlocked.Increment(ref ConstructedCount);
  }

  public int Id { get; }

  public static int Constructed => Volatile.Read(ref ConstructedCount);

  public static ILsSharedState? SeenByBehaviorLsSharedState { get; set; }

  public static ILsSharedState? SeenByHandlerLsSharedState { get; set; }

  public static void Reset()
  {
    Volatile.Write(ref ConstructedCount, 0);
    SeenByBehaviorLsSharedState = null;
    SeenByHandlerLsSharedState = null;
  }
}

public sealed class LsSharedBehavior(ILsSharedState lsSharedState) : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(proceed);
    LsSharedState.SeenByBehaviorLsSharedState = lsSharedState;
    await proceed();
  }
}

internal static class LsHandlers
{
  internal static string Shared(ILsSharedState lsSharedState)
  {
    LsSharedState.SeenByHandlerLsSharedState = lsSharedState;
    return "shared";
  }
}

public sealed class LsServerForwarder : INuruRouteForwarder
{
  public int Calls { get; private set; }

  public Task<NuruForwardResult> ForwardAsync(NuruApp nuruApp, NuruForwardRequest nuruForwardRequest, CancellationToken cancellationToken)
  {
    Calls++;
    return Task.FromResult(new NuruForwardResult(0, "from server\n", ""));
  }
}

[TestTag("Daemon")]
public class DaemonLazySingletonTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonLazySingletonTests>();

  private static NuruApp CreateServedApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("ls-app")
      .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<ILsWarmState, LsWarmState>())
      .Map("ls-measure {word}").WithHandler((string word, ILsWarmState lsWarmState) => lsWarmState.Measure(word)).AsQuery().Done()
      .Map("ls-twice {n:int}").WithHandler((int n, ILsWarmState lsWarmState) => (n * 2) + lsWarmState.Measure("")).AsQuery().Done()
      .AddServeRoute()
      .Build();
    return nuruApp;
  }

  public static async Task Should_not_construct_singletons_for_built_ins()
  {
    LsWarmState.Reset();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateServedApp(testTerminal);
    nuruApp.NuruRouteForwarder = new LsServerForwarder();

    (await nuruApp.ExecuteAsync(["--version"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["--capabilities"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["--help"])).ShouldBe(0);

    LsWarmState.Constructed.ShouldBe(0);
  }

  public static async Task Should_not_construct_singletons_for_a_parse_error()
  {
    LsWarmState.Reset();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateServedApp(testTerminal);
    nuruApp.NuruRouteForwarder = new LsServerForwarder();

    (await nuruApp.ExecuteAsync(["ls-twice", "abc"])).ShouldNotBe(0);

    LsWarmState.Constructed.ShouldBe(0);
  }

  public static async Task Should_not_construct_singletons_for_a_forwarded_call()
  {
    LsWarmState.Reset();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateServedApp(testTerminal);
    LsServerForwarder lsServerForwarder = new();
    nuruApp.NuruRouteForwarder = lsServerForwarder;

    (await nuruApp.ExecuteAsync(["ls-measure", "hello"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["ls-twice", "3"])).ShouldBe(0);

    lsServerForwarder.Calls.ShouldBe(2);
    testTerminal.Output.ShouldContain("from server");
    LsWarmState.Constructed.ShouldBe(0);
  }

  public static async Task Should_construct_a_singleton_once_when_a_route_runs_locally()
  {
    LsWarmState.Reset();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateServedApp(testTerminal);
    nuruApp.NuruRouteForwarder = null;

    (await nuruApp.ExecuteAsync(["ls-measure", "hello"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["ls-twice", "4"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["ls-measure", "hey"])).ShouldBe(0);

    testTerminal.Output.ShouldContain("5");
    testTerminal.Output.ShouldContain("8");
    testTerminal.Output.ShouldContain("3");
    LsWarmState.Constructed.ShouldBe(1);
  }

  public static async Task Should_share_one_singleton_between_a_behavior_and_the_handler()
  {
    LsWarmState.Reset();
    LsSharedState.Reset();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("ls-behavior-app")
      .ConfigureServices(serviceCollection =>
      {
        serviceCollection.AddSingleton<ILsSharedState, LsSharedState>();
        serviceCollection.AddSingleton<ILsWarmState, LsWarmState>();
      })
      .AddBehavior(typeof(LsSharedBehavior))
      .Map("ls-shared").WithHandler((ILsSharedState lsSharedState) => global::TimeWarp.Nuru.Tests.Daemon.LazySingletons.LsHandlers.Shared(lsSharedState)).AsQuery().Done()
      .Map("ls-other").WithHandler((ILsWarmState lsWarmState) => lsWarmState.Measure("x")).AsQuery().Done()
      .Build();

    (await nuruApp.ExecuteAsync(["ls-shared"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["ls-shared"])).ShouldBe(0);

    testTerminal.Output.ShouldContain("shared");
    LsSharedState.Constructed.ShouldBe(1);
    LsSharedState.SeenByHandlerLsSharedState.ShouldNotBeNull();
    LsSharedState.SeenByBehaviorLsSharedState.ShouldBeSameAs(LsSharedState.SeenByHandlerLsSharedState);
    LsWarmState.Constructed.ShouldBe(0);
  }
}
}
