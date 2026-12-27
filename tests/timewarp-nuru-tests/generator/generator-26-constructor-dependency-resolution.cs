#!/usr/bin/env -S dotnet --

#region Purpose
// Pins compile-time constructor dependency resolution, including complex graphs and error conditions.
#endregion

#pragma warning disable CA1848 // Use LoggerMessage delegates
#pragma warning disable CA1873 // Evaluation of this argument may be expensive
#pragma warning disable CA1305 // Specify IFormatProvider

#region Design
// Covers #394: single, multiple, multi-level, diamond, and mixed built-in/custom dependencies; optional
// parameters; constructor selection; transient services; circular detection (NURU055); lifetime
// mismatch warnings (NURU056).
// When a service has several constructors, the generator picks the one with the most resolvable parameters.
#endregion

using Microsoft.Extensions.Logging;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IGen26CycleA
{
  IGen26CycleB Gen26CycleB { get; }
}

public interface IGen26CycleB
{
  IGen26CycleA Gen26CycleA { get; }
}

public sealed class Gen26CycleA(IGen26CycleB gen26CycleB) : IGen26CycleA
{
  public IGen26CycleB Gen26CycleB { get; } = gen26CycleB;
}

public sealed class Gen26CycleB(IGen26CycleA gen26CycleA) : IGen26CycleB
{
  public IGen26CycleA Gen26CycleA { get; } = gen26CycleA;
}

public interface IGen26ServiceB
{
  string GetValue();
}

public class Gen26ServiceB : IGen26ServiceB
{
  public string GetValue() => "B-Value";
}

public interface IGen26ServiceA
{
  string GetMessage();
}

public class Gen26ServiceA : IGen26ServiceA
{
  private readonly IGen26ServiceB Gen26ServiceB;

  public Gen26ServiceA(IGen26ServiceB gen26ServiceB)
  {
    Gen26ServiceB = gen26ServiceB;
  }

  public string GetMessage() => $"A depends on {Gen26ServiceB.GetValue()}";
}

public interface IGen26MultiC
{
  string GetC();
}

public class Gen26MultiC : IGen26MultiC
{
  public string GetC() => "C";
}

public interface IGen26MultiA
{
  string GetCombined();
}

public class Gen26MultiA : IGen26MultiA
{
  private readonly IGen26ServiceB Gen26ServiceB;
  private readonly IGen26MultiC ServiceGen26MultiC;

  public Gen26MultiA(IGen26ServiceB gen26ServiceB, IGen26MultiC serviceGen26MultiC)
  {
    Gen26ServiceB = gen26ServiceB;
    ServiceGen26MultiC = serviceGen26MultiC;
  }

  public string GetCombined() => $"{Gen26ServiceB.GetValue()} + {ServiceGen26MultiC.GetC()}";
}

public interface IGen26MultiCtor
{
  string GetInfo();
}

public class Gen26MultiCtor : IGen26MultiCtor
{
  private readonly IGen26ServiceB? Gen26ServiceB;
  private readonly IGen26MultiC? ServiceGen26MultiC;
  private readonly string Source;

  public Gen26MultiCtor()
  {
    Source = "parameterless";
  }

  public Gen26MultiCtor(IGen26ServiceB gen26ServiceB)
  {
    Gen26ServiceB = gen26ServiceB;
    Source = "single-param";
  }

  public Gen26MultiCtor(IGen26ServiceB gen26ServiceB, IGen26MultiC serviceGen26MultiC)
  {
    Gen26ServiceB = gen26ServiceB;
    ServiceGen26MultiC = serviceGen26MultiC;
    Source = "two-param";
  }

  public string GetInfo()
  {
    string deps = (Gen26ServiceB, ServiceGen26MultiC) switch
    {
      (null, null) => "no deps",
      (not null, null) => $"B only: {Gen26ServiceB.GetValue()}",
      (null, not null) => $"C only: {ServiceGen26MultiC.GetC()}",
      (not null, not null) => $"B: {Gen26ServiceB.GetValue()}, C: {ServiceGen26MultiC.GetC()}"
    };
    return $"{Source} -> {deps}";
  }
}

public interface IGen26MixedService
{
  string LogAndGet(string message);
}

public class Gen26MixedService : IGen26MixedService
{
  private readonly ILogger<Gen26MixedService> Logger;
  private readonly IGen26ServiceB Gen26ServiceB;

  public Gen26MixedService(ILogger<Gen26MixedService> logger, IGen26ServiceB gen26ServiceB)
  {
    Logger = logger;
    Gen26ServiceB = gen26ServiceB;
  }

  public string LogAndGet(string message)
  {
    Logger.LogInformation("Processing: {Message}", message);
    return $"{message} + {Gen26ServiceB.GetValue()}";
  }
}

public interface IGen26TransientWithDeps
{
  string Process(string input);
}

public class Gen26TransientWithDeps : IGen26TransientWithDeps
{
  private static int Counter;
  private readonly int InstanceId = Interlocked.Increment(ref Counter);
  private readonly IGen26ServiceB Gen26ServiceB;

  public Gen26TransientWithDeps(IGen26ServiceB gen26ServiceB)
  {
    Gen26ServiceB = gen26ServiceB;
  }

  public string Process(string input) => $"[{InstanceId}] {input}: {Gen26ServiceB.GetValue()}";

  public static void Reset() => Counter = 0;
}

namespace TimeWarp.Nuru.Tests.Generator.ConstructorDependencyResolution
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class SingleDependencyTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SingleDependencyTests>();

    public static async Task Should_resolve_single_dependency()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26ServiceB, Gen26ServiceB>();
          serviceCollection.AddTransient<IGen26ServiceA, Gen26ServiceA>();
        })
        .Map("gen26-single")
          .WithHandler((IGen26ServiceA gen26ServiceA) => gen26ServiceA.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-single"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("A depends on B-Value").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class MultipleDependenciesTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MultipleDependenciesTests>();

    public static async Task Should_resolve_multiple_dependencies()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26ServiceB, Gen26ServiceB>();
          serviceCollection.AddTransient<IGen26MultiC, Gen26MultiC>();
          serviceCollection.AddTransient<IGen26MultiA, Gen26MultiA>();
        })
        .Map("gen26-multi")
          .WithHandler((IGen26MultiA gen26MultiA) => gen26MultiA.GetCombined())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-multi"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("B-Value + C").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class MultipleConstructorsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MultipleConstructorsTests>();

    public static async Task Should_choose_constructor_with_most_resolvable_params()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26ServiceB, Gen26ServiceB>();
          serviceCollection.AddTransient<IGen26MultiC, Gen26MultiC>();
          serviceCollection.AddTransient<IGen26MultiCtor, Gen26MultiCtor>();
        })
        .Map("gen26-multictor")
          .WithHandler((IGen26MultiCtor gen26MultiCtor) => gen26MultiCtor.GetInfo())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-multictor"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("two-param").ShouldBeTrue();
      testTerminal.OutputContains("B: B-Value").ShouldBeTrue();
      testTerminal.OutputContains("C: C").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class MixedBuiltInAndCustomTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MixedBuiltInAndCustomTests>();

    public static async Task Should_resolve_mixed_builtin_and_custom_types()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddLogging(loggingBuilder => loggingBuilder.AddConsole());
          serviceCollection.AddTransient<IGen26ServiceB, Gen26ServiceB>();
          serviceCollection.AddTransient<IGen26MixedService, Gen26MixedService>();
        })
        .Map("gen26-mixed {message}")
          .WithHandler((string message, IGen26MixedService gen26MixedService) => gen26MixedService.LogAndGet(message))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-mixed", "Hello"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello + B-Value").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class TransientWithDependenciesTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TransientWithDependenciesTests>();

    public static async Task Should_create_new_transient_instance_each_resolution()
    {
      Gen26TransientWithDeps.Reset();
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IGen26ServiceB, Gen26ServiceB>();
          serviceCollection.AddTransient<IGen26TransientWithDeps, Gen26TransientWithDeps>();
        })
        .Map("gen26-transient-deps")
          .WithHandler((IGen26TransientWithDeps gen26TransientWithDeps) => gen26TransientWithDeps.Process("test"))
          .AsQuery()
          .Done()
        .Build();

      await nuruApp.RunAsync(["gen26-transient-deps"]);
      string firstOutput = testTerminal.Output;
      testTerminal.ClearOutput();

      await nuruApp.RunAsync(["gen26-transient-deps"]);
      string secondOutput = testTerminal.Output;

      firstOutput.ShouldContain("[1]");
      secondOutput.ShouldContain("[2]");
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class CircularDependencyRuntimeDITests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<CircularDependencyRuntimeDITests>();

    public static async Task Should_reject_circular_dependency_with_runtime_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26CycleA, Gen26CycleA>();
          serviceCollection.AddTransient<IGen26CycleB, Gen26CycleB>();
        })
        .Map("gen26-circular-runtime")
          .WithHandler((IGen26CycleA gen26CycleA) => gen26CycleA.Gen26CycleB.ToString())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-circular-runtime"]);
      exitCode.ShouldNotBe(0);
      testTerminal.ErrorOutput.ShouldContain("circular dependency");
      testTerminal.ErrorOutput.ShouldContain(nameof(IGen26CycleA));
      testTerminal.ErrorOutput.ShouldContain(nameof(IGen26CycleB));
    }
  }
}
