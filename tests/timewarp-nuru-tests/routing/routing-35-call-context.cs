#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins NuruCallContext isolation: concurrent calls each get their own terminal, exit code, directory and DI
// scope (task 508-016).
#endregion

#region Design
// Handler lambdas are copied into generated code, which sees only file-level usings, so the handler types are
// declared at global scope.
// Concurrent calls must not leak into process state or into each other: each call has its own scope, instances
// and directory, and disposes its scope when it returns.
// Rendering as part of the call keeps the handler's exit code and the call's directory; a standalone render is
// the result's alone and starts at 0.
// .Exclusive() and [Exclusive] take the same app gate: never two at once.
#endregion

using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

#pragma warning disable CA1063 // Probes only record Dispose calls.
#pragma warning disable CA1816

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.CallContext
{

[TestTag("Routing")]
[TestTag("Concurrency")]
public class CallContextTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CallContextTests>();

  private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

  private static NuruApp CreateApp()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("rcc-hold {name}").WithHandler(async (string name, ITerminal terminal, CancellationToken cancellationToken) =>
      {
        await terminal.WriteLineAsync($"start {name}");
        await CcConsole.WriteLineAsync($"console {name}");
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
        NuruCallContext.CurrentExitCode = name == "a" ? 3 : 4;
        return $"{name}@{NuruCallContext.CurrentDirectory}|{NuruCallContext.GetFullPath("f.txt")}";
      }).AsCommand().Done()
      .Map("rcc-wait {name}").WithHandler(async (string name, CancellationToken cancellationToken) =>
      {
        try
        {
          await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
          CcRendezvous.CurrentCcRendezvous.Cancelled(name);
          throw;
        }
      }).AsCommand().Done()
      .Map("rcc-excl {n:int}").WithHandler((int n) => CcTracker.CurrentCcTracker.RunAsync(n)).AsCommand().Exclusive().Done()
      .Map<RccExclusiveCommand>()
      .Map("rcc-free {name}").WithHandler(async (string name, CancellationToken cancellationToken) =>
      {
        await CcTracker.CurrentCcTracker.RunAsync(0);
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
      }).AsCommand().Done()
      .Build();
    return nuruApp;
  }

  private static (NuruCallContext Context, TestTerminal Terminal) NewCall(string? directory = null)
  {
    TestTerminal testTerminal = new();
    return (new NuruCallContext(testTerminal, directory) { CaptureConsole = true }, testTerminal);
  }

  public static async Task Should_give_concurrent_calls_their_own_output_exit_code_and_directory()
  {
    NuruApp nuruApp = CreateApp();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    string dirA = Directory.CreateTempSubdirectory("rcc-a-").FullName;
    string dirB = Directory.CreateTempSubdirectory("rcc-b-").FullName;
    string processDirectory = Environment.CurrentDirectory;
    Environment.ExitCode = 0;
    (NuruCallContext aNuruCallContext, TestTerminal aTestTerminal) = NewCall(dirA);
    (NuruCallContext bNuruCallContext, TestTerminal bTestTerminal) = NewCall(dirB);
    using (aTestTerminal)
    using (bTestTerminal)
    {
      Task<int> a = nuruApp.ExecuteAsync(["rcc-hold", "a"], aNuruCallContext);
      Task<int> b = nuruApp.ExecuteAsync(["rcc-hold", "b"], bNuruCallContext);

      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
      CcRendezvous.CurrentCcRendezvous.ReleaseAll();

      (await a.WaitAsync(Limit)).ShouldBe(3);
      (await b.WaitAsync(Limit)).ShouldBe(4);
      aNuruCallContext.ExitCode.ShouldBe(3);
      bNuruCallContext.ExitCode.ShouldBe(4);

      aTestTerminal.Output.ShouldContain("start a");
      aTestTerminal.Output.ShouldContain("console a");
      aTestTerminal.Output.ShouldContain($"a@{dirA}|{Path.Combine(dirA, "f.txt")}");
      aTestTerminal.Output.ShouldNotContain(" b");
      bTestTerminal.Output.ShouldContain("start b");
      bTestTerminal.Output.ShouldContain("console b");
      bTestTerminal.Output.ShouldContain($"b@{dirB}|{Path.Combine(dirB, "f.txt")}");
      bTestTerminal.Output.ShouldNotContain(" a");
    }

    Environment.ExitCode.ShouldBe(0);
    Environment.CurrentDirectory.ShouldBe(processDirectory);
    NuruCallContext.CurrentNuruCallContext.ShouldBeNull();
    NuruCallContext.CurrentDirectory.ShouldBe(processDirectory);
  }

  public static async Task Should_carry_the_invoked_calls_exit_code_and_directory_into_render()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map<RccCodeQuery>()
      .Build();
    string directory = Directory.CreateTempSubdirectory("rcc-render-").FullName;
    Environment.ExitCode = 0;
    using JsonDocument argumentsJsonDocument = JsonDocument.Parse("""{"name":"f.txt","code":9}""");
    nuruApp.TryBind("rcc-code", argumentsJsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out _).ShouldBeTrue();

    (NuruCallContext nuruCallContext, TestTerminal testTerminal) = NewCall(directory);
    using (testTerminal)
    {
      object? result = await nuruApp.InvokeAsync(nuruBoundRequest!, nuruCallContext);
      nuruCallContext.ExitCode.ShouldBe(9);

      using TestTerminal renderedTestTerminal = new();
      (await nuruApp.RenderAsync(nuruBoundRequest!, result, renderedTestTerminal, nuruCallContext)).ShouldBe(9);
      nuruCallContext.ExitCode.ShouldBe(9);
      renderedTestTerminal.Output.ShouldBe($"f.txt->{Path.Combine(directory, "f.txt")}\n");

      using TestTerminal standaloneTestTerminal = new();
      (await nuruApp.RenderAsync(nuruBoundRequest!, result, standaloneTestTerminal)).ShouldBe(0);
    }

    Environment.ExitCode.ShouldBe(0);
  }

  public static async Task Should_set_the_process_exit_code_for_a_plain_run()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("rcc-exit {code:int}").WithHandler((int code) => { NuruCallContext.CurrentExitCode = code; }).AsCommand().Done()
      .Build();
    int exitCode = await nuruApp.RunAsync(["rcc-exit", "5"]);
    int processExitCode = Environment.ExitCode;
    Environment.ExitCode = 0;

    exitCode.ShouldBe(5);
    processExitCode.ShouldBe(5);
  }

  public static async Task Should_serialize_exclusive_routes_and_run_the_others_concurrently()
  {
    NuruApp nuruApp = CreateApp();
    CcTracker.CurrentCcTracker = new CcTracker();
    List<Task<int>> exclusive = [];
    List<TestTerminal> terminals = [];
    for (int i = 0; i < 6; i++)
    {
      (NuruCallContext nuruCallContext, TestTerminal testTerminal) = NewCall();
      terminals.Add(testTerminal);
      string[] args = i % 2 == 0 ? ["rcc-excl", "1"] : ["rcc-excl-attr", "1"];
      exclusive.Add(nuruApp.ExecuteAsync(args, nuruCallContext));
    }

    int[] exits = await Task.WhenAll(exclusive).WaitAsync(Limit);
    exits.ShouldAllBe(code => code == 0);
    CcTracker.CurrentCcTracker.MaxActive.ShouldBe(1);
    CcTracker.CurrentCcTracker.Runs.ShouldBe(6);

    CcTracker.CurrentCcTracker = new CcTracker();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 4);
    List<Task<int>> free = [];
    for (int i = 0; i < 4; i++)
    {
      (NuruCallContext nuruCallContext, TestTerminal testTerminal) = NewCall();
      terminals.Add(testTerminal);
      free.Add(nuruApp.ExecuteAsync(["rcc-free", $"f{i}"], nuruCallContext));
    }

    await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);
    CcRendezvous.CurrentCcRendezvous.ReleaseAll();
    (await Task.WhenAll(free).WaitAsync(Limit)).ShouldAllBe(code => code == 0);
    foreach (TestTerminal terminalTestTerminal in terminals)
      terminalTestTerminal.Dispose();
  }

  public static async Task Should_cancel_only_the_cancelled_call()
  {
    NuruApp nuruApp = CreateApp();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 1);
    (NuruCallContext aNuruCallContext, TestTerminal aTestTerminal) = NewCall();
    (NuruCallContext bNuruCallContext, TestTerminal bTestTerminal) = NewCall();
    using (aTestTerminal)
    using (bTestTerminal)
    using (CancellationTokenSource cancelACancellationTokenSource = new())
    {
      Task<int> a = nuruApp.ExecuteAsync(["rcc-wait", "a"], aNuruCallContext, cancelACancellationTokenSource.Token);
      Task<int> b = nuruApp.ExecuteAsync(["rcc-hold", "b"], bNuruCallContext);
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);

      await cancelACancellationTokenSource.CancelAsync();
      await Should.ThrowAsync<OperationCanceledException>(() => a.WaitAsync(Limit));
      CcRendezvous.CurrentCcRendezvous.CancelledNames.ShouldBe(["a"]);
      b.IsCompleted.ShouldBeFalse();

      CcRendezvous.CurrentCcRendezvous.ReleaseAll();
      (await b.WaitAsync(Limit)).ShouldBe(4);
    }
  }

  public static async Task Should_give_each_concurrent_call_its_own_service_scope()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .ConfigureServices(services =>
      {
        services.AddScoped<IRccScoped, RccScoped>();
        services.AddCommandScoped<IRccCommand, RccCommand>();
        services.AddSessionScoped<IRccSession, RccSession>();
      })
      .Map("rcc-scope {name}").WithHandler(async (string name, IRccScoped scoped, IRccCommand command, IRccSession session, CancellationToken cancellationToken) =>
      {
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
        return $"{scoped.Id}:{command.Id}:{session.Id}:{scoped.Disposed}{command.Disposed}{session.Disposed}";
      }).AsQuery().Done()
      .Build();

    await AssertScopesAsync(nuruApp);
  }

  public static async Task Should_give_each_concurrent_call_its_own_service_scope_with_runtime_di()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseMicrosoftDependencyInjection()
      .ConfigureServices(services =>
      {
        services.AddScoped<IRccScoped, RccScoped>();
        services.AddCommandScoped<IRccCommand, RccCommand>();
        services.AddSessionScoped<IRccSession, RccSession>();
      })
      .Map("rcc-scope {name}").WithHandler(async (string name, IRccScoped scoped, IRccCommand command, IRccSession session, CancellationToken cancellationToken) =>
      {
        await CcRendezvous.CurrentCcRendezvous.EnterAsync(name, cancellationToken);
        return $"{scoped.Id}:{command.Id}:{session.Id}:{scoped.Disposed}{command.Disposed}{session.Disposed}";
      }).AsQuery().Done()
      .Build();

    await AssertScopesAsync(nuruApp);
  }

  private static async Task AssertScopesAsync(NuruApp nuruApp)
  {
    RccProbe.Reset();
    CcRendezvous.CurrentCcRendezvous = new CcRendezvous(expected: 2);
    (NuruCallContext aNuruCallContext, TestTerminal aTestTerminal) = NewCall();
    (NuruCallContext bNuruCallContext, TestTerminal bTestTerminal) = NewCall();
    using (aTestTerminal)
    using (bTestTerminal)
    {
      Task<int> a = nuruApp.ExecuteAsync(["rcc-scope", "a"], aNuruCallContext);
      Task<int> b = nuruApp.ExecuteAsync(["rcc-scope", "b"], bNuruCallContext);
      await CcRendezvous.CurrentCcRendezvous.AllEntered.WaitAsync(Limit);

      CcRendezvous.CurrentCcRendezvous.Release("a");
      (await a.WaitAsync(Limit)).ShouldBe(0, aTestTerminal.ErrorOutput);
      CcRendezvous.CurrentCcRendezvous.Release("b");
      (await b.WaitAsync(Limit)).ShouldBe(0, bTestTerminal.ErrorOutput);

      string[] partsA = aTestTerminal.Output.Trim().Split(':');
      string[] partsB = bTestTerminal.Output.Trim().Split(':');
      partsA[0].ShouldNotBe(partsB[0]);
      partsA[1].ShouldNotBe(partsB[1]);
      partsA[2].ShouldNotBe(partsB[2]);
      partsA[3].ShouldBe("FalseFalseFalse");
      partsB[3].ShouldBe("FalseFalseFalse");

      RccProbe.Created.Count.ShouldBe(6);
      RccProbe.Created.ShouldAllBe(probe => probe.Disposed);
    }
  }
}

[NuruRoute("rcc-excl-attr")]
[Exclusive]
public sealed class RccExclusiveCommand : ICommand<Unit>
{
  [Parameter]
  public int N { get; set; }

  public sealed class Handler : IRequestHandler<RccExclusiveCommand, Unit>
  {
    public async ValueTask<Unit> Handle(RccExclusiveCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await CcTracker.CurrentCcTracker.RunAsync(command.N);
      return Unit.Value;
    }
  }
}

[NuruRoute("rcc-code", Description = "Set the exit code, return a path result")]
public sealed class RccCodeQuery : IQuery<CcPathResult>
{
  [Option("name", Description = "The name")]
  public string Name { get; set; } = "";

  [Option("code", Description = "The exit code")]
  public int Code { get; set; }

  public sealed class Handler : IRequestHandler<RccCodeQuery, CcPathResult>
  {
    public async ValueTask<CcPathResult> Handle(RccCodeQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      await Task.Yield();
      NuruCallContext.CurrentExitCode = query.Code;
      return new CcPathResult(query.Name);
    }
  }
}

}

public interface IRccProbe
{
  int Id { get; }

  bool Disposed { get; }
}

public interface IRccScoped : IRccProbe;

public interface IRccCommand : IRccProbe;

public interface IRccSession : IRccProbe;

public abstract class RccProbe : IRccProbe, IDisposable
{
  private static int NextId;

  public static ConcurrentBag<RccProbe> Created { get; private set; } = [];

  protected RccProbe()
  {
    Id = Interlocked.Increment(ref NextId);
    Created.Add(this);
  }

  public int Id { get; }

  public bool Disposed { get; private set; }

  public static void Reset() => Created = [];

  public void Dispose()
  {
    Disposed = true;
    GC.SuppressFinalize(this);
  }
}

public sealed class RccScoped : RccProbe, IRccScoped;

public sealed class RccCommand : RccProbe, IRccCommand;

public sealed class RccSession : RccProbe, IRccSession;
