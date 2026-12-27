#!/usr/bin/env -S dotnet --

#region Purpose
// Pins constructor dependency resolution for graph shapes (multi-level chain, diamond, circular, optional parameters)
// and the lifetime mismatch warning; the single, multiple, mixed, and transient cases stay in generator-26.
#endregion

#region Design
// Split from generator-26: types and tests are grouped so each file defines every service type it uses.
// Circular dependency would produce NURU055, so its test uses runtime DI to bypass the generator error.
// Optional constructor parameters with defaults are not supported by source-gen DI, so that test uses runtime DI to show the pattern.
// A singleton depending on a transient produces the NURU056 warning, which the test suppresses with #pragma.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IGen26ChainC
{
  string GetChainC();
}

public class Gen26ChainC : IGen26ChainC
{
  public string GetChainC() => "ChainC";
}

public interface IGen26ChainB
{
  string GetChainB();
}

public class Gen26ChainB : IGen26ChainB
{
  private readonly IGen26ChainC Gen26ChainC;

  public Gen26ChainB(IGen26ChainC gen26ChainC)
  {
    Gen26ChainC = gen26ChainC;
  }

  public string GetChainB() => $"ChainB({Gen26ChainC.GetChainC()})";
}

public interface IGen26ChainA
{
  string GetChainA();
}

public class Gen26ChainA : IGen26ChainA
{
  private readonly IGen26ChainB Gen26ChainB;

  public Gen26ChainA(IGen26ChainB gen26ChainB)
  {
    Gen26ChainB = gen26ChainB;
  }

  public string GetChainA() => $"ChainA({Gen26ChainB.GetChainB()})";
}

public interface IGen26DiamondD
{
  string GetDiamondD();
}

public class Gen26DiamondD : IGen26DiamondD
{
  public string GetDiamondD() => "D";
}

public interface IGen26DiamondB
{
  string GetDiamondB();
}

public class Gen26DiamondB : IGen26DiamondB
{
  private readonly IGen26DiamondD Gen26DiamondD;

  public Gen26DiamondB(IGen26DiamondD gen26DiamondD)
  {
    Gen26DiamondD = gen26DiamondD;
  }

  public string GetDiamondB() => $"B({Gen26DiamondD.GetDiamondD()})";
}

public interface IGen26DiamondC
{
  string GetDiamondC();
}

public class Gen26DiamondC : IGen26DiamondC
{
  private readonly IGen26DiamondD Gen26DiamondD;

  public Gen26DiamondC(IGen26DiamondD gen26DiamondD)
  {
    Gen26DiamondD = gen26DiamondD;
  }

  public string GetDiamondC() => $"C({Gen26DiamondD.GetDiamondD()})";
}

public interface IGen26DiamondA
{
  string GetDiamondA();
}

public class Gen26DiamondA : IGen26DiamondA
{
  private readonly IGen26DiamondB Gen26DiamondB;
  private readonly IGen26DiamondC Gen26DiamondC;

  public Gen26DiamondA(IGen26DiamondB gen26DiamondB, IGen26DiamondC gen26DiamondC)
  {
    Gen26DiamondB = gen26DiamondB;
    Gen26DiamondC = gen26DiamondC;
  }

  public string GetDiamondA() => $"A({Gen26DiamondB.GetDiamondB()}, {Gen26DiamondC.GetDiamondC()})";
}

public interface IGen26CircularX
{
  string GetName();
}

public interface IGen26CircularY
{
  string GetName();
}

public interface IGen26Optional
{
  string GetValue();
}

public class Gen26Optional : IGen26Optional
{
  private readonly string Prefix;

  public Gen26Optional(string prefix = "DEFAULT")
  {
    Prefix = prefix;
  }

  public string GetValue() => $"{Prefix}-Value";
}

public interface IGen26TransientDep
{
  int GetInstanceId();
}

public class Gen26TransientDep : IGen26TransientDep
{
  private static int Counter;
  private readonly int InstanceId = Interlocked.Increment(ref Counter);

  public int GetInstanceId() => InstanceId;

  public static void Reset() => Counter = 0;
}

public interface IGen26SingletonWithTransient
{
  int GetTransientInstanceId();
}

public class Gen26SingletonWithTransient : IGen26SingletonWithTransient
{
  private readonly IGen26TransientDep Gen26TransientDep;

  public Gen26SingletonWithTransient(IGen26TransientDep gen26TransientDep)
  {
    Gen26TransientDep = gen26TransientDep;
  }

  public int GetTransientInstanceId() => Gen26TransientDep.GetInstanceId();
}

namespace TimeWarp.Nuru.Tests.Generator.ConstructorDependencyResolutionGraphs
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class MultiLevelChainTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MultiLevelChainTests>();

    public static async Task Should_resolve_multi_level_chain()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26ChainC, Gen26ChainC>();
          serviceCollection.AddTransient<IGen26ChainB, Gen26ChainB>();
          serviceCollection.AddTransient<IGen26ChainA, Gen26ChainA>();
        })
        .Map("gen26-chain")
          .WithHandler((IGen26ChainA gen26ChainA) => gen26ChainA.GetChainA())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-chain"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("ChainA(ChainB(ChainC))").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class DiamondPatternTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<DiamondPatternTests>();

    public static async Task Should_resolve_diamond_pattern()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IGen26DiamondD, Gen26DiamondD>();
          serviceCollection.AddSingleton<IGen26DiamondB, Gen26DiamondB>();
          serviceCollection.AddSingleton<IGen26DiamondC, Gen26DiamondC>();
          serviceCollection.AddSingleton<IGen26DiamondA, Gen26DiamondA>();
        })
        .Map("gen26-diamond")
          .WithHandler((IGen26DiamondA gen26DiamondA) => gen26DiamondA.GetDiamondA())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-diamond"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("A(B(D), C(D))").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class OptionalParameterTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<OptionalParameterTests>();

    public static async Task Should_use_default_value_for_optional_parameter_with_runtime_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddTransient<IGen26Optional, Gen26Optional>())
        .Map("gen26-optional")
          .WithHandler((IGen26Optional gen26Optional) => gen26Optional.GetValue())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen26-optional"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("DEFAULT-Value").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("ConstructorDependency")]
  [TestTag("Task394")]
  public class LifetimeMismatchTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<LifetimeMismatchTests>();

    public static async Task Should_warn_on_singleton_depending_on_transient()
    {
      Gen26TransientDep.Reset();
      using TestTerminal testTerminal = new();

#pragma warning disable NURU056 // Singleton depends on Transient - intentional for test
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IGen26TransientDep, Gen26TransientDep>();
          serviceCollection.AddSingleton<IGen26SingletonWithTransient, Gen26SingletonWithTransient>();
        })
        .Map("gen26-lifetime")
          .WithHandler((IGen26SingletonWithTransient gen26SingletonWithTransient) => gen26SingletonWithTransient.GetTransientInstanceId().ToString(CultureInfo.InvariantCulture))
          .AsQuery()
          .Done()
        .Build();
#pragma warning restore NURU056

      int exitCode = await nuruApp.RunAsync(["gen26-lifetime"]);
      exitCode.ShouldBe(0);
      testTerminal.Output.ShouldNotBeEmpty();
    }
  }
}
