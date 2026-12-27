#!/usr/bin/env -S dotnet --

#region Purpose
// Kanban 544: when one compilation builds several apps, each app's loggers must come from its own
// AddLogging factory. The generator used to pick the first app's factory for every app, so a second
// app logged through the first app's providers and minimum level, and an app with no AddLogging still
// got a real logger. These tests run three apps in one file: one at Information, one at Warning, one
// with no logging. Each logs from a delegate handler, an endpoint handler constructor, a singleton
// service constructor, and a behavior constructor, and each entry must reach only its own app's sink.
// The service pair Gen70.Alpha.Worker / Gen70.Beta.Worker shares a short name: their ILogger<T> fields
// used to be named by short class name, so the generated code declared __fw_ILogger_Worker twice.
#endregion

#region Design
// The capture provider takes an app tag, and the AddLogging lambda body is copied into each app's
// per-app factory, so a sink entry names the factory it went through. All apps use Map<T>() so the CI
// multi-mode assembly, which builds many apps, adds no foreign endpoints. Runs in multi-mode too: that
// assembly is exactly the several-apps compilation this checks.
// The delegate handler body is copied into generated code, so the helper it calls must be public.
// Each app owns its logger factory: the first-built app must not hand its factory to every other app, so apps are run in a mixed order to prove no app inherits another's state.
// An app with Information logs both levels while a Warning app drops Information, and an app with no AddLogging logs nothing (NullLoggers).
// Same-named services in two namespaces each get a logger of their own category.
#endregion

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public static class Gen70LogSink
{
  public static System.Collections.Concurrent.ConcurrentQueue<string> EntriesConcurrentQueue { get; } = new();
}

public sealed class Gen70CaptureProvider(string appTag) : ILoggerProvider
{
  public ILogger CreateLogger(string categoryName) => new CaptureLogger(appTag, categoryName);
  public void Dispose() { }

  private sealed class CaptureLogger(string appTag, string categoryName) : ILogger
  {
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
      Gen70LogSink.EntriesConcurrentQueue.Enqueue($"{appTag}|{logLevel}|{categoryName}|{formatter(state, exception)}");
  }
}

public sealed class Gen70DelegateCategory;

public static class Gen70DelegateLogs
{
  public static string Log(ILogger<Gen70DelegateCategory> logger)
  {
#pragma warning disable CA1848 // Use LoggerMessage delegates
    logger.LogInformation("gen70-delegate-info");
    logger.LogWarning("gen70-delegate-warning");
#pragma warning restore CA1848
    return "gen70 delegate done";
  }
}

#pragma warning disable CA1848 // Use LoggerMessage delegates
public sealed class Gen70LoggingBehavior(ILogger<Gen70LoggingBehavior> logger) : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(behaviorContext);
    ArgumentNullException.ThrowIfNull(proceed);

    logger.LogInformation("gen70-behavior-info");
    logger.LogWarning("gen70-behavior-warning");
    await proceed();
  }
}

[NuruRoute("gen70-work", Description = "Logs through constructor-injected loggers")]
public sealed class Gen70WorkCommand : ICommand<Unit>
{
  public sealed class Handler(
    ILogger<Gen70WorkCommand> logger,
    Gen70.Alpha.Worker alphaWorker,
    Gen70.Beta.Worker betaWorker,
    ITerminal terminal) : IRequestHandler<Gen70WorkCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Gen70WorkCommand request, CancellationToken cancellationToken)
    {
      logger.LogInformation("gen70-endpoint-info");
      logger.LogWarning("gen70-endpoint-warning");
      alphaWorker.Log();
      betaWorker.Log();
      await terminal.WriteLineAsync("gen70 done");
      return Unit.Value;
    }
  }
}

namespace Gen70.Alpha
{
  public sealed class Worker(ILogger<Worker> logger)
  {
    public void Log()
    {
      logger.LogInformation("gen70-alpha-info");
      logger.LogWarning("gen70-alpha-warning");
    }
  }
}

namespace Gen70.Beta
{
  public sealed class Worker(ILogger<Worker> logger)
  {
    public void Log()
    {
      logger.LogInformation("gen70-beta-info");
      logger.LogWarning("gen70-beta-warning");
    }
  }
}
#pragma warning restore CA1848

namespace TimeWarp.Nuru.Tests.Generator.Gen70PerAppLoggerFactory
{
  [TestTag("generator")]
  public class PerAppLoggerFactoryTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<PerAppLoggerFactoryTests>();

    private static readonly string[] Sources = ["delegate", "behavior", "endpoint", "alpha", "beta"];

    public static async Task Should_create_a_factory_per_instance_at_one_build_site()
    {
      Gen70LogSink.EntriesConcurrentQueue.Clear();
      for (int index = 0; index < 2; index++)
      {
        using TestTerminal testTerminal = new();
        await using NuruApp nuruApp = NuruApp.CreateBuilder()
          .UseTerminal(testTerminal)
          .ConfigureServices(serviceCollection => serviceCollection.AddLogging(loggingBuilder =>
            loggingBuilder.AddProvider(new Gen70CaptureProvider(Guid.NewGuid().ToString()))))
          .Map("gen70-instance").WithHandler((ILogger<Gen70DelegateCategory> logger) => Gen70DelegateLogs.Log(logger)).AsCommand().Done()
          .Build();

        await nuruApp.ExecuteAsync(["gen70-instance"]);
        await nuruApp.ExecuteAsync(["gen70-instance"]);
      }

      string[] tags = [.. Gen70LogSink.EntriesConcurrentQueue
        .Where(entry => entry.EndsWith("gen70-delegate-warning", StringComparison.Ordinal))
        .Select(entry => entry.Split('|')[0])];
      tags.Length.ShouldBe(4);
      tags[0].ShouldBe(tags[1]);
      tags[2].ShouldBe(tags[3]);
      tags[0].ShouldNotBe(tags[2]);
    }

    public static async Task Should_log_each_app_through_its_own_factory()
    {
      using TestTerminal infoTestTerminal = new();
      await using NuruApp infoNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(infoTestTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddLogging(loggingBuilder => loggingBuilder
            .AddProvider(new Gen70CaptureProvider("info"))
            .SetMinimumLevel(LogLevel.Information));
          serviceCollection.AddSingleton<Gen70.Alpha.Worker>();
          serviceCollection.AddSingleton<Gen70.Beta.Worker>();
        })
        .AddBehavior(typeof(Gen70LoggingBehavior))
        .Map<Gen70WorkCommand>()
        .Map("gen70-delegate").WithHandler((ILogger<Gen70DelegateCategory> logger) => Gen70DelegateLogs.Log(logger)).AsCommand().Done()
        .Build();

      using TestTerminal warningTestTerminal = new();
      await using NuruApp warningNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(warningTestTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddLogging(loggingBuilder => loggingBuilder
            .AddProvider(new Gen70CaptureProvider("warning"))
            .SetMinimumLevel(LogLevel.Warning));
          serviceCollection.AddSingleton<Gen70.Alpha.Worker>();
          serviceCollection.AddSingleton<Gen70.Beta.Worker>();
        })
        .AddBehavior(typeof(Gen70LoggingBehavior))
        .Map<Gen70WorkCommand>()
        .Map("gen70-delegate").WithHandler((ILogger<Gen70DelegateCategory> logger) => Gen70DelegateLogs.Log(logger)).AsCommand().Done()
        .Build();

      using TestTerminal silentTestTerminal = new();
      await using NuruApp silentNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(silentTestTerminal)
        .ConfigureServices(serviceCollection =>
        {
          serviceCollection.AddSingleton<Gen70.Alpha.Worker>();
          serviceCollection.AddSingleton<Gen70.Beta.Worker>();
        })
        .AddBehavior(typeof(Gen70LoggingBehavior))
        .Map<Gen70WorkCommand>()
        .Map("gen70-delegate").WithHandler((ILogger<Gen70DelegateCategory> logger) => Gen70DelegateLogs.Log(logger)).AsCommand().Done()
        .Build();

      Gen70LogSink.EntriesConcurrentQueue.Clear();
      int warningWork = await warningNuruApp.RunAsync(["gen70-work"]);
      int warningDelegate = await warningNuruApp.RunAsync(["gen70-delegate"]);
      int silentWork = await silentNuruApp.RunAsync(["gen70-work"]);
      int silentDelegate = await silentNuruApp.RunAsync(["gen70-delegate"]);
      int infoWork = await infoNuruApp.RunAsync(["gen70-work"]);
      int infoDelegate = await infoNuruApp.RunAsync(["gen70-delegate"]);

      int[] exitCodes = [warningWork, warningDelegate, silentWork, silentDelegate, infoWork, infoDelegate];
      exitCodes.ShouldAllBe(static code => code == 0);
      infoTestTerminal.OutputContains("gen70 done").ShouldBeTrue();
      warningTestTerminal.OutputContains("gen70 done").ShouldBeTrue();
      silentTestTerminal.OutputContains("gen70 done").ShouldBeTrue();

      string[] entries = [.. Gen70LogSink.EntriesConcurrentQueue];
      foreach (string source in Sources)
      {
        entries.ShouldContain(e => e.StartsWith("info|Information|", StringComparison.Ordinal) && e.Contains($"gen70-{source}-info", StringComparison.Ordinal), source);
        entries.ShouldContain(e => e.StartsWith("info|Warning|", StringComparison.Ordinal) && e.Contains($"gen70-{source}-warning", StringComparison.Ordinal), source);
        entries.ShouldContain(e => e.StartsWith("warning|Warning|", StringComparison.Ordinal) && e.Contains($"gen70-{source}-warning", StringComparison.Ordinal), source);
        entries.ShouldNotContain(e => e.StartsWith("warning|", StringComparison.Ordinal) && e.Contains($"gen70-{source}-info", StringComparison.Ordinal), source);
      }

      entries.Count(e => e.StartsWith("info|", StringComparison.Ordinal)).ShouldBe(12, string.Join("\n", entries));
      entries.Count(e => e.StartsWith("warning|", StringComparison.Ordinal)).ShouldBe(6, string.Join("\n", entries));
      entries.Length.ShouldBe(18, string.Join("\n", entries));

      entries.ShouldContain($"info|Information|{typeof(Gen70.Alpha.Worker).FullName}|gen70-alpha-info");
      entries.ShouldContain($"info|Information|{typeof(Gen70.Beta.Worker).FullName}|gen70-beta-info");
    }
  }
}
