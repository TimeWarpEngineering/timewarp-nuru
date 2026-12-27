#!/usr/bin/env -S dotnet --

#region Purpose
// Pins REPL and single-run lifetimes for Singleton, Scoped, and Transient services,
// covering source-generated DI and UseMicrosoftDependencyInjection().
#endregion

using Microsoft.Extensions.DependencyInjection;

#pragma warning disable CA1000 // Static counters are per closed probe type.
#pragma warning disable CA1002 // Test lists are mutated by handlers.
#pragma warning disable CA1063 // Probes only count Dispose calls.
#pragma warning disable CA1816
#pragma warning disable CA2211

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public static class Gen51Stats<TMarker>
{
  public static int FailuresRemaining;
  public static int NextId;
  public static int AsyncDisposeCount;
  public static int DisposeCount;
  public static readonly List<int> Seen = [];
  public static readonly List<int> DisposedAtEntry = [];
  public static readonly List<bool> Same = [];

  public static void Reset()
  {
    FailuresRemaining = 0;
    NextId = 0;
    AsyncDisposeCount = 0;
    DisposeCount = 0;
    Seen.Clear();
    DisposedAtEntry.Clear();
    Same.Clear();
  }
}

public class Gen51Probe<TMarker> : IDisposable, IAsyncDisposable
{
  public int Id { get; } = ++Gen51Stats<TMarker>.NextId;

  public void Dispose() => Gen51Stats<TMarker>.DisposeCount++;

  public ValueTask DisposeAsync()
  {
    Gen51Stats<TMarker>.AsyncDisposeCount++;
    if (Gen51Stats<TMarker>.FailuresRemaining > 0)
    {
      Gen51Stats<TMarker>.FailuresRemaining--;
      return ValueTask.FromException(new InvalidOperationException($"dispose probe {Id}"));
    }

    return default;
  }
}

public interface IGen51Singleton
{
  int Id { get; }
}

public interface IGen51Scoped
{
  int Id { get; }
}

public interface IGen51Transient
{
  int Id { get; }
}

public interface IGen51SingletonBag
{
  IGen51Singleton InnerGen51Singleton { get; }
}

public interface IGen51ScopedBag
{
  IGen51Scoped InnerGen51Scoped { get; }
}

public interface IGen51TransientBag
{
  IGen51Transient InnerGen51Transient { get; }
}

public sealed class Gen51Singleton : Gen51Probe<Gen51Singleton>, IGen51Singleton;
public sealed class Gen51SingletonBag(IGen51Singleton innerGen51Singleton) : IGen51SingletonBag
{
  public IGen51Singleton InnerGen51Singleton { get; } = innerGen51Singleton;
}

public sealed class Gen51Scoped : Gen51Probe<Gen51Scoped>, IGen51Scoped;
public sealed class Gen51ScopedBag(IGen51Scoped innerGen51Scoped) : IGen51ScopedBag
{
  public IGen51Scoped InnerGen51Scoped { get; } = innerGen51Scoped;
}

public sealed class Gen51Transient : Gen51Probe<Gen51Transient>, IGen51Transient;
public sealed class Gen51TransientBag(IGen51Transient innerGen51Transient) : IGen51TransientBag
{
  public IGen51Transient InnerGen51Transient { get; } = innerGen51Transient;
}

public sealed record Gen51Ping : IQuery<string>;

public sealed class Gen51PingHandler : IRequestHandler<Gen51Ping, string>
{
  public ValueTask<string> Handle(Gen51Ping query, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(query);
    return ValueTask.FromResult("pong");
  }
}

namespace TimeWarp.Nuru.Tests.Generator.ReplServiceScopes
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("REPL")]
  public class SourceGenReplScopeTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SourceGenReplScopeTests>();

    public static async Task Should_keep_single_run_lifetimes()
    {
      Gen51Apps.ResetAll();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(Gen51Apps.RegisterServices)
        .AddRepl()
        .Map("check").WithHandler(Gen51Apps.Check).AsQuery().Done()
        .Map("ping").WithHandler(Gen51Apps.Ping).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["check"]);

      exitCode.ShouldBe(0);
      Gen51Stats<Gen51Singleton>.Seen.Count.ShouldBe(1);
      Gen51Stats<Gen51Singleton>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Transient>.Same.ShouldBe([false]);

      int singletonId = Gen51Stats<Gen51Singleton>.Seen[0];
      int scopedId = Gen51Stats<Gen51Scoped>.Seen[0];
      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["check"]);

      exitCode.ShouldBe(0);
      Gen51Stats<Gen51Singleton>.Seen[1].ShouldBe(singletonId);
      Gen51Stats<Gen51Scoped>.Seen[1].ShouldBe(scopedId);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(0);
    }

    public static async Task Should_finish_cleanup_and_start_fresh_after_disposal_errors()
    {
      Gen51Apps.ResetAll();
      Gen51Stats<Gen51Transient>.FailuresRemaining = 2;
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("exit");
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(Gen51Apps.RegisterServices)
        .AddRepl(replOptions => replOptions.ContinueOnError = true)
        .Map("check").WithHandler(Gen51Apps.Check).AsQuery().Done()
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      string output = testTerminal.Output + testTerminal.ErrorOutput;
      output.ShouldContain("dispose probe 1");
      output.ShouldContain("dispose probe 2");
      Gen51Stats<Gen51Scoped>.Seen.ShouldBe([1, 2]);
      Gen51Stats<Gen51Scoped>.DisposedAtEntry.ShouldBe([0, 1]);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(2);
      Gen51Stats<Gen51Transient>.AsyncDisposeCount.ShouldBe(4);
    }

    public static async Task Should_scope_repl_commands_and_resolve_mediator()
    {
      Gen51Apps.ResetAll();
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("ping");
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("exit");
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(Gen51Apps.RegisterServices)
        .AddRepl()
        .Map("check").WithHandler(Gen51Apps.Check).AsQuery().Done()
        .Map("ping").WithHandler(Gen51Apps.Ping).AsQuery().Done()
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      Gen51Stats<Gen51Singleton>.Seen.Count.ShouldBe(2);
      Gen51Stats<Gen51Singleton>.Seen[0].ShouldBe(Gen51Stats<Gen51Singleton>.Seen[1]);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.Seen[0].ShouldNotBe(Gen51Stats<Gen51Scoped>.Seen[1]);
      Gen51Stats<Gen51Scoped>.DisposedAtEntry[0].ShouldBe(0);
      Gen51Stats<Gen51Scoped>.DisposedAtEntry[1].ShouldBeGreaterThan(0);
      Gen51Stats<Gen51Transient>.Same.ShouldBe([false, false]);
      testTerminal.OutputContains("pong").ShouldBeTrue();
    }

    public static async Task Should_not_open_command_scope_for_autostart_repl()
    {
      await Gen51Apps.AssertAutoStartRepl(useRuntimeDi: false);
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("RuntimeDI")]
  [TestTag("REPL")]
  public class RuntimeDiReplScopeTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RuntimeDiReplScopeTests>();

    public static async Task Should_keep_single_run_lifetimes()
    {
      Gen51Apps.ResetAll();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Gen51Apps.RegisterServices)
        .AddRepl()
        .Map("check").WithHandler(Gen51Apps.Check).AsQuery().Done()
        .Map("ping").WithHandler(Gen51Apps.Ping).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["check"]);

      exitCode.ShouldBe(0);
      Gen51Stats<Gen51Singleton>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Transient>.Same.ShouldBe([false]);

      int singletonId = Gen51Stats<Gen51Singleton>.Seen[0];
      int scopedId = Gen51Stats<Gen51Scoped>.Seen[0];
      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["check"]);

      exitCode.ShouldBe(0);
      Gen51Stats<Gen51Singleton>.Seen[1].ShouldBe(singletonId);
      Gen51Stats<Gen51Scoped>.Seen[1].ShouldBe(scopedId);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
    }

    public static async Task Should_scope_repl_commands_and_resolve_mediator()
    {
      Gen51Apps.ResetAll();
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("ping");
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("exit");
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Gen51Apps.RegisterServices)
        .AddRepl()
        .Map("check").WithHandler(Gen51Apps.Check).AsQuery().Done()
        .Map("ping").WithHandler(Gen51Apps.Ping).AsQuery().Done()
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      Gen51Stats<Gen51Singleton>.Seen[0].ShouldBe(Gen51Stats<Gen51Singleton>.Seen[1]);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.Seen[0].ShouldNotBe(Gen51Stats<Gen51Scoped>.Seen[1]);
      Gen51Stats<Gen51Scoped>.DisposedAtEntry[1].ShouldBeGreaterThan(0);
      Gen51Stats<Gen51Transient>.Same.ShouldBe([false, false]);
      testTerminal.OutputContains("pong").ShouldBeTrue();
    }

    public static async Task Should_not_open_command_scope_for_autostart_repl()
    {
      await Gen51Apps.AssertAutoStartRepl(useRuntimeDi: true);
    }
  }

  internal static class Gen51Apps
  {
    internal static void ResetAll()
    {
      Gen51Stats<Gen51Singleton>.Reset();
      Gen51Stats<Gen51Scoped>.Reset();
      Gen51Stats<Gen51Transient>.Reset();
    }

    internal static void RegisterServices(IServiceCollection serviceCollection)
    {
      serviceCollection.AddSingleton<IGen51Singleton, Gen51Singleton>();
      serviceCollection.AddSingleton<IGen51SingletonBag, Gen51SingletonBag>();
      serviceCollection.AddScoped<IGen51Scoped, Gen51Scoped>();
      serviceCollection.AddScoped<IGen51ScopedBag, Gen51ScopedBag>();
      serviceCollection.AddTransient<IGen51Transient, Gen51Transient>();
      serviceCollection.AddTransient<IGen51TransientBag, Gen51TransientBag>();
    }

    internal static string Check
    (
      IGen51Singleton gen51Singleton,
      IGen51SingletonBag gen51SingletonBag,
      IGen51Scoped gen51Scoped,
      IGen51ScopedBag gen51ScopedBag,
      IGen51Transient gen51Transient,
      IGen51TransientBag gen51TransientBag
    )
    {
      Note(Gen51Stats<Gen51Singleton>.Seen, Gen51Stats<Gen51Singleton>.DisposedAtEntry, Gen51Stats<Gen51Singleton>.Same, gen51Singleton.Id, Gen51Stats<Gen51Singleton>.AsyncDisposeCount, ReferenceEquals(gen51Singleton, gen51SingletonBag.InnerGen51Singleton));
      Note(Gen51Stats<Gen51Scoped>.Seen, Gen51Stats<Gen51Scoped>.DisposedAtEntry, Gen51Stats<Gen51Scoped>.Same, gen51Scoped.Id, Gen51Stats<Gen51Scoped>.AsyncDisposeCount, ReferenceEquals(gen51Scoped, gen51ScopedBag.InnerGen51Scoped));
      Note(Gen51Stats<Gen51Transient>.Seen, Gen51Stats<Gen51Transient>.DisposedAtEntry, Gen51Stats<Gen51Transient>.Same, gen51Transient.Id, Gen51Stats<Gen51Transient>.AsyncDisposeCount, ReferenceEquals(gen51Transient, gen51TransientBag.InnerGen51Transient));
      return "ok";
    }

    internal static ValueTask<string> Ping(ISender sender) => sender.Send(new Gen51Ping());

    internal static async Task AssertAutoStartRepl(bool useRuntimeDi)
    {
      ResetAll();
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("check");
      testTerminal.QueueLine("exit");
      NuruAppBuilder nuruAppBuilder = NuruApp.CreateBuilder().UseTerminal(testTerminal);
      if (useRuntimeDi)
        nuruAppBuilder.UseMicrosoftDependencyInjection();

      NuruApp nuruApp = nuruAppBuilder
        .ConfigureServices(RegisterServices)
        .AddRepl(replOptions => replOptions.AutoStartWhenEmpty = true)
        .Map("check").WithHandler(Check).AsQuery().Done()
        .Map("ping").WithHandler(Ping).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync([]);

      exitCode.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.NextId.ShouldBe(1);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Scoped>.DisposeCount.ShouldBe(0);
    }

    internal static void Note(List<int> seen, List<int> disposedAtEntry, List<bool> same, int id, int disposed, bool identical)
    {
      disposedAtEntry.Add(disposed);
      seen.Add(id);
      same.Add(identical);
    }
  }
}
