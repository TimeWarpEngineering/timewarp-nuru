#!/usr/bin/env -S dotnet --

#region Purpose
// Pins generator injection of singleton, transient, and ITerminal services configured via ConfigureServices().
#endregion

#region Design
// Service types are declared at global scope so the generator can discover them.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface IGreeter
{
  string Greet(string name);
}

public interface IFormatter
{
  string Format(string text);
}

public class Greeter : IGreeter
{
  public string Greet(string name) => $"Hello, {name}!";
}

public class Formatter : IFormatter
{
  public string Format(string text) => text?.ToUpperInvariant() ?? string.Empty;
}

namespace TimeWarp.Nuru.Tests.Generator.StaticServiceInjection
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("Task292")]
  public class StaticServiceInjectionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<StaticServiceInjectionTests>();

    public static async Task Should_inject_singleton_service()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .ConfigureServices(services =>
        {
          services.AddSingleton<IGreeter, Greeter>();
        })
        .Map("svc04-greet {name}")
          .WithHandler((string name, IGreeter greeter) => greeter.Greet(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["svc04-greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, World!").ShouldBeTrue();
    }

    public static async Task Should_inject_transient_service()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .ConfigureServices(services =>
        {
          services.AddTransient<IFormatter, Formatter>();
        })
        .Map("svc04-format {text}")
          .WithHandler((string text, IFormatter formatter) => formatter.Format(text))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["svc04-format", "hello"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("HELLO").ShouldBeTrue();
    }

    public static async Task Should_inject_multiple_services()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .ConfigureServices(services =>
        {
          services.AddSingleton<IGreeter, Greeter>();
          services.AddTransient<IFormatter, Formatter>();
        })
        .Map("svc04-greet-formatted {name}")
          .WithHandler((string name, IGreeter greeter, IFormatter formatter) =>
            formatter.Format(greeter.Greet(name)))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["svc04-greet-formatted", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("HELLO, WORLD!").ShouldBeTrue();
    }

    public static async Task Should_inject_iterminal_builtin_service()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("svc04-terminal-test")
          .WithHandler((ITerminal t) =>
          {
            t.WriteLine("Terminal injection works!");
            return 0;
          })
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["svc04-terminal-test"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Terminal injection works!").ShouldBeTrue();
    }
  }
}
