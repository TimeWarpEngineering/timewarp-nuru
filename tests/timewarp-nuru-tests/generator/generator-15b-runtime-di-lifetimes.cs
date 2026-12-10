#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that UseMicrosoftDependencyInjection() keeps singleton and transient lifetimes for services with constructor
// dependencies at runtime.
#endregion

#region Design
// Split from generator-15 (#392): the counter types live with the lifetime tests so each file defines every type it uses.
// Transient and singleton counters are separate types so they do not conflict through the shared ServiceProvider.
#endregion

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IRdi15TransientCounter
{
  int GetInstanceId();
}

public class Rdi15TransientCounter : IRdi15TransientCounter
{
  private static int s_instanceCount;
  private readonly int _instanceId;

  public Rdi15TransientCounter()
  {
    _instanceId = Interlocked.Increment(ref s_instanceCount);
  }

  public int GetInstanceId() => _instanceId;

  public static void Reset() => s_instanceCount = 0;
}

public interface IRdi15SingletonCounter
{
  int GetInstanceId();
}

public class Rdi15SingletonCounter : IRdi15SingletonCounter
{
  private static int s_instanceCount;
  private readonly int _instanceId;

  public Rdi15SingletonCounter()
  {
    _instanceId = Interlocked.Increment(ref s_instanceCount);
  }

  public int GetInstanceId() => _instanceId;

  public static void Reset() => s_instanceCount = 0;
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

    public static async Task Should_respect_transient_lifetime()
    {
      Rdi15TransientCounter.Reset();
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(services =>
        {
          services.AddTransient<IRdi15TransientCounter, Rdi15TransientCounter>();
        })
        .Map("rdi15-transient-counter")
          .WithHandler((IRdi15TransientCounter counter) => counter.GetInstanceId().ToString(CultureInfo.InvariantCulture))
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
        .ConfigureServices(services =>
        {
          services.AddSingleton<IRdi15SingletonCounter, Rdi15SingletonCounter>();
        })
        .Map("rdi15-singleton-counter")
          .WithHandler((IRdi15SingletonCounter counter) => counter.GetInstanceId().ToString(CultureInfo.InvariantCulture))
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
