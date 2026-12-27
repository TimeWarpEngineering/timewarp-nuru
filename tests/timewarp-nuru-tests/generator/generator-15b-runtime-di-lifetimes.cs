#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that UseMicrosoftDependencyInjection() keeps singleton and transient lifetimes for services with constructor
// dependencies at runtime.
#endregion

#region Design
// Split from generator-15 (#392): the counter types live with the lifetime tests so each file defines every type it uses.
// Build twice at the same site to exercise the same generated interceptor with two runtime DI roots.
#endregion

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IRdi15Writer
{
  void Write();
}

public sealed class Rdi15Writer(ITerminal terminal) : IRdi15Writer, IAsyncDisposable
{
  private int Count;

  public void Write() => terminal.WriteLine($"write-{++Count}");

  public async ValueTask DisposeAsync()
  {
    await terminal.WriteLineAsync("writer-disposed");
  }
}

public sealed class Rdi15Scope(ITerminal terminal) : IDisposable
{
  public bool IsDisposed { get; private set; }

  public void Dispose()
  {
    IsDisposed = true;
    terminal.WriteLine("scope-disposed");
  }
}

public sealed class Rdi15Leaf(ITerminal terminal) : IDisposable
{
  public bool IsDisposed { get; private set; }

  public void Dispose()
  {
    IsDisposed = true;
    terminal.WriteLine("leaf-disposed");
  }
}

public sealed class Rdi15Branch(ITerminal terminal, Rdi15Leaf rdi15Leaf) : IDisposable
{
  public bool IsLeafDisposed => rdi15Leaf.IsDisposed;
  public void Dispose() => terminal.WriteLine("branch-disposed");
}

public sealed class Rdi15Behavior(ITerminal terminal, Rdi15Scope rdi15Scope, Rdi15Branch rdi15Branch) : INuruBehavior, IDisposable
{
  private int Count;

  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(proceed);
    ObjectDisposedException.ThrowIf(rdi15Branch.IsLeafDisposed, rdi15Branch);
    ObjectDisposedException.ThrowIf(rdi15Scope.IsDisposed, rdi15Scope);
    await terminal.WriteLineAsync($"behavior-{++Count}");
    await proceed();
  }

  public void Dispose() => terminal.WriteLine("behavior-disposed");
}

public interface IRdi15TransientCounter
{
  int GetInstanceId();
}

public class Rdi15TransientCounter : IRdi15TransientCounter
{
  private static int InstanceCount;
  private readonly int InstanceId;

  public Rdi15TransientCounter()
  {
    InstanceId = Interlocked.Increment(ref InstanceCount);
  }

  public int GetInstanceId() => InstanceId;

  public static void Reset() => InstanceCount = 0;
}

public interface IRdi15SingletonCounter
{
  int GetInstanceId();
}

public class Rdi15SingletonCounter : IRdi15SingletonCounter
{
  private static int InstanceCount;
  private readonly int InstanceId;

  public Rdi15SingletonCounter()
  {
    InstanceId = Interlocked.Increment(ref InstanceCount);
  }

  public int GetInstanceId() => InstanceId;

  public static void Reset() => InstanceCount = 0;
}

namespace TimeWarp.Nuru.Tests.Generator.RuntimeDILifetimes
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("RuntimeDI")]
  [TestTag("Task392")]
  public class RuntimeDILifetimeTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RuntimeDILifetimeTests>();

    public static async Task Should_keep_runtime_roots_and_behaviors_on_their_app()
    {
      using TestTerminal firstTestTerminal = new();
      using TestTerminal secondTestTerminal = new();
      List<NuruApp> nuruApps = [];
      foreach (TestTerminal testTerminal in new[] { firstTestTerminal, secondTestTerminal })
      {
        NuruApp nuruApp = NuruApp.CreateBuilder()
          .UseTerminal(testTerminal)
          .UseMicrosoftDependencyInjection()
          .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<IRdi15Writer, Rdi15Writer>().AddScoped<Rdi15Scope>()
            .AddTransient<Rdi15Leaf>().AddTransient<Rdi15Branch>())
          .AddBehavior(typeof(Rdi15Behavior))
          .Map("rdi15-write").WithHandler((IRdi15Writer rdi15Writer) => rdi15Writer.Write()).AsCommand().Done()
          .Build();
        nuruApps.Add(nuruApp);
      }

      await VerifyIsolationAsync(nuruApps, firstTestTerminal, secondTestTerminal);
    }

    public static async Task Should_keep_generated_singletons_and_behaviors_on_their_app()
    {
      using TestTerminal firstTestTerminal = new();
      using TestTerminal secondTestTerminal = new();
      List<NuruApp> nuruApps = [];
      foreach (TestTerminal testTerminal in new[] { firstTestTerminal, secondTestTerminal })
      {
        NuruApp nuruApp = NuruApp.CreateBuilder()
          .UseTerminal(testTerminal)
          .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<IRdi15Writer, Rdi15Writer>().AddScoped<Rdi15Scope>()
            .AddTransient<Rdi15Leaf>().AddTransient<Rdi15Branch>())
          .AddBehavior(typeof(Rdi15Behavior))
          .Map("rdi15-write").WithHandler((IRdi15Writer rdi15Writer) => rdi15Writer.Write()).AsCommand().Done()
          .Build();
        nuruApps.Add(nuruApp);
      }

      await VerifyIsolationAsync(nuruApps, firstTestTerminal, secondTestTerminal);
    }

    private static async Task VerifyIsolationAsync(List<NuruApp> nuruApps, TestTerminal firstTestTerminal, TestTerminal secondTestTerminal)
    {
      (await nuruApps[0].ExecuteAsync(["rdi15-write"], new NuruCallContext(firstTestTerminal))).ShouldBe(0);
      (await nuruApps[1].ExecuteAsync(["rdi15-write"], new NuruCallContext(secondTestTerminal))).ShouldBe(0);
      await nuruApps[1].DisposeAsync();
      await nuruApps[1].DisposeAsync();
      (await nuruApps[0].ExecuteAsync(["rdi15-write"], new NuruCallContext(firstTestTerminal))).ShouldBe(0);

      firstTestTerminal.Output.Trim().ShouldBe($"behavior-1{Environment.NewLine}write-1{Environment.NewLine}behavior-2{Environment.NewLine}write-2");
      string.Join(",", secondTestTerminal.Output.Trim().Split(Environment.NewLine).Order(StringComparer.Ordinal)).ShouldBe("behavior-1,behavior-disposed,branch-disposed,leaf-disposed,scope-disposed,write-1,writer-disposed");
      await nuruApps[0].DisposeAsync();
      firstTestTerminal.Output.ShouldContain("writer-disposed");
      firstTestTerminal.Output.ShouldContain("scope-disposed");
    }

    public static async Task Should_respect_transient_lifetime()
    {
      Rdi15TransientCounter.Reset();
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddTransient<IRdi15TransientCounter, Rdi15TransientCounter>())
        .Map("rdi15-transient-counter")
          .WithHandler((IRdi15TransientCounter rdi15TransientCounter) => rdi15TransientCounter.GetInstanceId().ToString(CultureInfo.InvariantCulture))
          .AsQuery()
          .Done()
        .Build();

      await nuruApp.RunAsync(["rdi15-transient-counter"]);
      string firstOutput = testTerminal.Output;
      testTerminal.ClearOutput();

      await nuruApp.RunAsync(["rdi15-transient-counter"]);
      string secondOutput = testTerminal.Output;

      firstOutput.ShouldContain("1");
      secondOutput.ShouldContain("2");
    }

    public static async Task Should_respect_singleton_lifetime()
    {
      Rdi15SingletonCounter.Reset();
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<IRdi15SingletonCounter, Rdi15SingletonCounter>())
        .Map("rdi15-singleton-counter")
          .WithHandler((IRdi15SingletonCounter rdi15SingletonCounter) => rdi15SingletonCounter.GetInstanceId().ToString(CultureInfo.InvariantCulture))
          .AsQuery()
          .Done()
        .Build();

      await nuruApp.RunAsync(["rdi15-singleton-counter"]);
      string firstOutput = testTerminal.Output;
      testTerminal.ClearOutput();

      await nuruApp.RunAsync(["rdi15-singleton-counter"]);
      string secondOutput = testTerminal.Output;

      firstOutput.ShouldContain("1");
      secondOutput.ShouldContain("1");
    }
  }
}
