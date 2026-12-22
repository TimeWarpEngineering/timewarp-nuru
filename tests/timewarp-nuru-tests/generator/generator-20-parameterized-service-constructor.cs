#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that services with constructor dependencies are resolved at compile time as new T(deps), not by runtime DI.
#endregion

#region Design
// The endpoint with a parameterized-constructor singleton is STANDALONE ONLY: [NuruRoute] endpoints are collected globally in the CI
// multi-mode compilation, so any other app using unfiltered DiscoverEndpoints() would pick it up and fail NURU050 because the service is not registered.
// It is exercised by the second phase of run-ci-tests.cs and by running this file directly.
// Non-configuration dependencies need no AddConfiguration(), which proves resolution is compile-time and independent of configuration.
#endregion

#pragma warning disable CA1849 // Call async methods when in async method

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen20ParameterizedServiceConstructor
{

public interface IFormatter
{
  string Format(string input);
}

public class FormatterService : IFormatter
{
  private readonly IConfiguration Configuration;

  public FormatterService(IConfiguration configuration)
  {
    Configuration = configuration;
  }

  public string Format(string input)
  {
    string prefix = Configuration["Formatter:Prefix"] ?? "[DEFAULT]";
    return $"{prefix} {input}";
  }
}

public interface IPrefix
{
  string GetValue();
}

public class PrefixService : IPrefix
{
  public string GetValue() => "Hi";
}

public interface IGreeter
{
  string Greet(string name);
}

public class GreeterService : IGreeter
{
  private readonly IPrefix Prefix;

  public GreeterService(IPrefix prefix)
  {
    Prefix = prefix;
  }

  public string Greet(string name) => $"{Prefix.GetValue()}, {name}!";
}

public interface ICounter
{
  int Increment();
}

public class CounterService : ICounter
{
  private int Count;
  public int Increment() => ++Count;
}

public interface IMessageBuilder
{
  string Build(string name);
}

public class MessageBuilderService : IMessageBuilder
{
  private readonly IGreeter Greeter;

  public MessageBuilderService(IGreeter greeter)
  {
    Greeter = greeter;
  }

  public string Build(string name) => $"[{Greeter.Greet(name)}]";
}

public interface IWorkspaceService
{
  string GetWorkspace();
}

public class WorkspaceService : IWorkspaceService
{
  public string GetWorkspace() => "/home/user/workspace";
}

public interface IKanbanService
{
  string ListTasks();
}

public class KanbanService : IKanbanService
{
  private readonly IWorkspaceService WorkspaceService;

  public KanbanService(IWorkspaceService workspaceService)
  {
    WorkspaceService = workspaceService;
  }

  public string ListTasks() => $"Tasks in {WorkspaceService.GetWorkspace()}";
}

#if !JARIBU_MULTI
[NuruRoute("gen20-kanban", Description = "List kanban tasks")]
public sealed class Gen20KanbanQuery : IQuery<Unit>
{
  public sealed class Handler(ITerminal terminal, IKanbanService kanbanService) : IRequestHandler<Gen20KanbanQuery, Unit>
  {
    public ValueTask<Unit> Handle(Gen20KanbanQuery query, CancellationToken cancellationToken)
    {
      terminal.WriteLine(kanbanService.ListTasks());
      return Unit.ValueTask;
    }
  }
}
#endif

  [TestTag("generator")]
  [TestTag("DI")]
  [TestTag("Task426")]
  public class ParameterizedServiceConstructorTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ParameterizedServiceConstructorTests>();

    public static async Task Should_resolve_service_with_configuration_dependency()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .ConfigureServices(serviceCollection => serviceCollection.AddTransient<IFormatter, FormatterService>())
        .Map("gen20-format {input}")
          .WithHandler((string input, IFormatter formatter) => formatter.Format(input))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen20-format", "Hello"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("[DEFAULT] Hello").ShouldBeTrue();
    }

    public static async Task Should_resolve_service_with_registered_service_dependency()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IPrefix, PrefixService>();
          serviceCollection.AddTransient<IGreeter, GreeterService>();
        })
        .Map("gen20-greet {name}")
          .WithHandler((string name, IGreeter greeter) => greeter.Greet(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen20-greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hi, World!").ShouldBeTrue();
    }

    public static async Task Should_resolve_mixed_parameterless_and_parameterized_services()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<ICounter, CounterService>();
          serviceCollection.AddTransient<IPrefix, PrefixService>();
          serviceCollection.AddTransient<IGreeter, GreeterService>();
        })
        .Map("gen20-mixed {name}")
          .WithHandler((string name, ICounter counter, IGreeter greeter) =>
            $"{counter.Increment()}: {greeter.Greet(name)}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen20-mixed", "Test"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("1: Hi, Test!").ShouldBeTrue();
    }

    public static async Task Should_resolve_transitive_dependencies()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddTransient<IPrefix, PrefixService>();
          serviceCollection.AddTransient<IGreeter, GreeterService>();
          serviceCollection.AddTransient<IMessageBuilder, MessageBuilderService>();
        })
        .Map("gen20-transitive {name}")
          .WithHandler((string name, IMessageBuilder messageBuilder) => messageBuilder.Build(name))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen20-transitive", "Deep"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("[Hi, Deep!]").ShouldBeTrue();
    }

#if !JARIBU_MULTI
    public static async Task Should_resolve_singleton_with_constructor_deps_in_endpoint()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<IWorkspaceService, WorkspaceService>();
          serviceCollection.AddSingleton<IKanbanService, KanbanService>();
        })
        .DiscoverEndpoints()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen20-kanban"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Tasks in /home/user/workspace").ShouldBeTrue();
    }
#endif
  }
}
