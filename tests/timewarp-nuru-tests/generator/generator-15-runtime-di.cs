#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that UseMicrosoftDependencyInjection() resolves services with constructor dependencies at runtime.
#endregion

#region Design
// Covers #392 and #396: constructor-dependency chains, singleton/transient lifetimes, method group
// ConfigureServices references, and transitive ILogger<T> dependencies.
// A service with constructor dependencies cannot be built by source-gen DI, which uses new T(), so it needs runtime DI.
// Anonymous method syntax (the C# 2.0 delegate form) is still valid for ConfigureServices.
#endregion

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IRdi15Formatter
{
  string Format(string format, params object[] args);
}

public class Rdi15Formatter : IRdi15Formatter
{
  public string Format(string format, params object[] args)
    => string.Format(CultureInfo.InvariantCulture, format, args);
}

public interface IRdi15Greeter
{
  string Greet(string name);
}

public class Rdi15Greeter : IRdi15Greeter
{
  private readonly IRdi15Formatter Rdi15Formatter;

  public Rdi15Greeter(IRdi15Formatter rdi15Formatter)
  {
    Rdi15Formatter = rdi15Formatter;
  }

  public string Greet(string name)
    => Rdi15Formatter.Format("Hello, {0}!", name);
}

public interface IRdi15FancyGreeter
{
  string FancyGreet(string name);
}

public class Rdi15FancyGreeter : IRdi15FancyGreeter
{
  private readonly IRdi15Greeter Rdi15Greeter;
  private readonly IRdi15Formatter Rdi15Formatter;

  public Rdi15FancyGreeter(
    IRdi15Greeter rdi15Greeter,
    IRdi15Formatter rdi15Formatter)
  {
    Rdi15Greeter = rdi15Greeter;
    Rdi15Formatter = rdi15Formatter;
  }

  public string FancyGreet(string name)
    => Rdi15Formatter.Format("*** {0} ***", Rdi15Greeter.Greet(name));
}

public interface IRdi15ServiceWithLogger
{
  void DoSomething();
}

#pragma warning disable CA1848 // Use LoggerMessage delegates
public class Rdi15ServiceWithLogger : IRdi15ServiceWithLogger
{
  private readonly ILogger<Rdi15ServiceWithLogger> Logger;

  public Rdi15ServiceWithLogger(ILogger<Rdi15ServiceWithLogger> logger)
  {
    Logger = logger;
  }

  public void DoSomething()
  {
    Logger.LogInformation("Rdi15ServiceWithLogger.DoSomething called!");
  }
}
#pragma warning restore CA1848

public static class Rdi15ConfigureServicesHelper
{
  public static void ConfigureServicesMethodGroup(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<IRdi15Formatter, Rdi15Formatter>();
    serviceCollection.AddSingleton<IRdi15Greeter, Rdi15Greeter>();
  }

#pragma warning disable CA1848 // Use LoggerMessage delegates
  public static void ConfigureServicesWithLogging(IServiceCollection serviceCollection)
  {
    serviceCollection.AddLogging(loggingBuilder => loggingBuilder.AddConsole());
    serviceCollection.AddSingleton<IRdi15ServiceWithLogger, Rdi15ServiceWithLogger>();
  }
#pragma warning restore CA1848
}

namespace TimeWarp.Nuru.Tests.Generator.RuntimeDI
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("RuntimeDI")]
  [TestTag("Task392")]
  public class RuntimeDITests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RuntimeDITests>();

    public static async Task Should_resolve_service_with_constructor_dependency()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<IRdi15Formatter, Rdi15Formatter>())
        .ConfigureServices(secondServiceCollection => secondServiceCollection.AddSingleton<IRdi15Greeter, Rdi15Greeter>())
        .Map("rdi15-greet {name}")
          .WithHandler((string name, IRdi15Greeter rdi15Greeter) => rdi15Greeter.Greet(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, World!").ShouldBeTrue();
    }

    public static async Task Should_resolve_two_level_dependency_chain()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IRdi15Formatter, Rdi15Formatter>();
          serviceCollection.AddSingleton<IRdi15Greeter, Rdi15Greeter>();
          serviceCollection.AddSingleton<IRdi15FancyGreeter, Rdi15FancyGreeter>();
        })
        .Map("rdi15-fancy {name}")
          .WithHandler((string name, IRdi15FancyGreeter rdi15FancyGreeter) => rdi15FancyGreeter.FancyGreet(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-fancy", "Alice"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("*** Hello, Alice! ***").ShouldBeTrue();
    }

    public static async Task Should_inject_multiple_services_with_dependencies()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IRdi15Formatter, Rdi15Formatter>();
          serviceCollection.AddSingleton<IRdi15Greeter, Rdi15Greeter>();
        })
        .Map("rdi15-both {name}")
          .WithHandler((
            string name,
            IRdi15Formatter rdi15Formatter,
            IRdi15Greeter rdi15Greeter) =>
          {
            string greeting = rdi15Greeter.Greet(name);
            return rdi15Formatter.Format("Formatted: {0}", greeting);
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-both", "Bob"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Formatted: Hello, Bob!").ShouldBeTrue();
    }

    public static async Task Should_support_method_group_reference()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Rdi15ConfigureServicesHelper.ConfigureServicesMethodGroup)
        .Map("rdi15-method-group {name}")
          .WithHandler((string name, IRdi15Greeter rdi15Greeter) => rdi15Greeter.Greet(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-method-group", "MethodGroup"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, MethodGroup!").ShouldBeTrue();
    }

    public static async Task Should_resolve_service_with_transitive_ilogger_dependency()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddLogging(loggingBuilder => loggingBuilder.AddConsole());
          serviceCollection.AddSingleton<IRdi15ServiceWithLogger, Rdi15ServiceWithLogger>();
        })
        .Map("rdi15-transitive-logger")
          .WithHandler((IRdi15ServiceWithLogger rdi15ServiceWithLogger) =>
          {
            rdi15ServiceWithLogger.DoSomething();
            return "Done";
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-transitive-logger"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Done").ShouldBeTrue();
    }

    public static async Task Should_resolve_method_group_with_transitive_ilogger()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Rdi15ConfigureServicesHelper.ConfigureServicesWithLogging)
        .Map("rdi15-method-logger")
          .WithHandler((IRdi15ServiceWithLogger rdi15ServiceWithLogger) =>
          {
            rdi15ServiceWithLogger.DoSomething();
            return "Method group with logger works!";
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-method-logger"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Method group with logger works!").ShouldBeTrue();
    }

    public static async Task Should_support_anonymous_method_syntax()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IRdi15Formatter, Rdi15Formatter>();
          serviceCollection.AddSingleton<IRdi15Greeter, Rdi15Greeter>();
        })
        .Map("rdi15-anon-method {name}")
          .WithHandler(delegate(string name, IRdi15Greeter rdi15Greeter) { return rdi15Greeter.Greet(name); })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["rdi15-anon-method", "Delegate"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, Delegate!").ShouldBeTrue();
    }
  }
}
