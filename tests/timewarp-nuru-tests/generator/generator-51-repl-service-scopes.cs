#!/usr/bin/env -S dotnet --

#region Purpose
// Pins REPL and single-run lifetimes for Singleton, SessionScoped, CommandScoped, Scoped, and Transient services,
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
  public static int NextId;
  public static int AsyncDisposeCount;
  public static int DisposeCount;
  public static readonly List<int> Seen = [];
  public static readonly List<int> DisposedAtEntry = [];
  public static readonly List<bool> Same = [];

  public static void Reset()
  {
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
    return default;
  }
}

public interface IGen51Singleton
{
  int Id { get; }
}

public interface IGen51Session
{
  int Id { get; }
}

public interface IGen51Command
{
  int Id { get; }

  IGen51Session Gen51Session { get; }
}

public interface IGen51Scoped
{
  int Id { get; }
}

public interface IGen51ScopedOnSession
{
  IGen51Session Gen51Session { get; }
}

public interface IGen51Transient
{
  int Id { get; }
}

public interface IGen51SingletonBag
{
  IGen51Singleton InnerGen51Singleton { get; }
}

public interface IGen51SessionBag
{
  IGen51Session InnerGen51Session { get; }
}

public interface IGen51CommandBag
{
  IGen51Command InnerGen51Command { get; }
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

public sealed class Gen51Session : Gen51Probe<Gen51Session>, IGen51Session;
public sealed class Gen51SessionBag(IGen51Session innerGen51Session) : IGen51SessionBag
{
  public IGen51Session InnerGen51Session { get; } = innerGen51Session;
}

public sealed class Gen51Command(IGen51Session gen51Session) : Gen51Probe<Gen51Command>, IGen51Command
{
  public IGen51Session Gen51Session { get; } = gen51Session;
}

public sealed class Gen51CommandBag(IGen51Command innerGen51Command) : IGen51CommandBag
{
  public IGen51Command InnerGen51Command { get; } = innerGen51Command;
}

public sealed class Gen51Scoped : Gen51Probe<Gen51Scoped>, IGen51Scoped;
public sealed class Gen51ScopedOnSession(IGen51Session gen51Session) : IGen51ScopedOnSession
{
  public IGen51Session Gen51Session { get; } = gen51Session;
}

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
      Gen51Stats<Gen51Session>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Session>.DisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Command>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Command>.AsyncDisposeCount.ShouldBe(1);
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
      Gen51Stats<Gen51Session>.Seen[1].ShouldNotBe(Gen51Stats<Gen51Session>.Seen[0]);
      Gen51Stats<Gen51Session>.Same.ShouldBe([true, true]);
      Gen51Stats<Gen51Command>.Seen[1].ShouldNotBe(Gen51Stats<Gen51Command>.Seen[0]);
      Gen51Stats<Gen51Singleton>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.AsyncDisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(2);
      Gen51Stats<Gen51Command>.AsyncDisposeCount.ShouldBe(2);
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
      Gen51Stats<Gen51Session>.Seen[0].ShouldBe(Gen51Stats<Gen51Session>.Seen[1]);
      Gen51Stats<Gen51Session>.Same.ShouldBe([true, true]);
      Gen51Stats<Gen51Session>.DisposedAtEntry.ShouldBe([0, 0]);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Session>.DisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Command>.Seen[0].ShouldNotBe(Gen51Stats<Gen51Command>.Seen[1]);
      Gen51Stats<Gen51Command>.DisposedAtEntry[0].ShouldBe(0);
      Gen51Stats<Gen51Command>.DisposedAtEntry[1].ShouldBeGreaterThan(0);
      Gen51Stats<Gen51Command>.Same.ShouldBe([true, true]);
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
      Gen51Stats<Gen51Session>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Command>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Command>.AsyncDisposeCount.ShouldBe(1);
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
      Gen51Stats<Gen51Session>.Seen[1].ShouldNotBe(Gen51Stats<Gen51Session>.Seen[0]);
      Gen51Stats<Gen51Command>.Seen[1].ShouldNotBe(Gen51Stats<Gen51Command>.Seen[0]);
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
      Gen51Stats<Gen51Session>.Seen[0].ShouldBe(Gen51Stats<Gen51Session>.Seen[1]);
      Gen51Stats<Gen51Session>.Same.ShouldBe([true, true]);
      Gen51Stats<Gen51Session>.DisposedAtEntry.ShouldBe([0, 0]);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Command>.Seen[0].ShouldNotBe(Gen51Stats<Gen51Command>.Seen[1]);
      Gen51Stats<Gen51Command>.DisposedAtEntry[1].ShouldBeGreaterThan(0);
      Gen51Stats<Gen51Command>.Same.ShouldBe([true, true]);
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
      Gen51Stats<Gen51Session>.Reset();
      Gen51Stats<Gen51Command>.Reset();
      Gen51Stats<Gen51Scoped>.Reset();
      Gen51Stats<Gen51Transient>.Reset();
    }

    internal static void RegisterServices(IServiceCollection serviceCollection)
    {
      serviceCollection.AddSingleton<IGen51Singleton, Gen51Singleton>();
      serviceCollection.AddSingleton<IGen51SingletonBag, Gen51SingletonBag>();
      serviceCollection.AddSessionScoped<IGen51Session, Gen51Session>();
      serviceCollection.AddSessionScoped<IGen51SessionBag, Gen51SessionBag>();
      serviceCollection.AddCommandScoped<IGen51Command, Gen51Command>();
      serviceCollection.AddCommandScoped<IGen51CommandBag, Gen51CommandBag>();
      serviceCollection.AddScoped<IGen51Scoped, Gen51Scoped>();
      serviceCollection.AddScoped<IGen51ScopedOnSession, Gen51ScopedOnSession>();
      serviceCollection.AddScoped<IGen51ScopedBag, Gen51ScopedBag>();
      serviceCollection.AddTransient<IGen51Transient, Gen51Transient>();
      serviceCollection.AddTransient<IGen51TransientBag, Gen51TransientBag>();
    }

    internal static string Check
    (
      IGen51Singleton gen51Singleton,
      IGen51SingletonBag gen51SingletonBag,
      IGen51Session gen51Session,
      IGen51SessionBag gen51SessionBag,
      IGen51Command gen51Command,
      IGen51CommandBag gen51CommandBag,
      IGen51Scoped gen51Scoped,
      IGen51ScopedOnSession gen51ScopedOnSession,
      IGen51ScopedBag gen51ScopedBag,
      IGen51Transient gen51Transient,
      IGen51TransientBag gen51TransientBag
    )
    {
      Note(Gen51Stats<Gen51Singleton>.Seen, Gen51Stats<Gen51Singleton>.DisposedAtEntry, Gen51Stats<Gen51Singleton>.Same, gen51Singleton.Id, Gen51Stats<Gen51Singleton>.AsyncDisposeCount, ReferenceEquals(gen51Singleton, gen51SingletonBag.InnerGen51Singleton));
      Note(Gen51Stats<Gen51Session>.Seen, Gen51Stats<Gen51Session>.DisposedAtEntry, Gen51Stats<Gen51Session>.Same, gen51Session.Id, Gen51Stats<Gen51Session>.AsyncDisposeCount, ReferenceEquals(gen51Session, gen51SessionBag.InnerGen51Session) && ReferenceEquals(gen51Session, gen51Command.Gen51Session) && ReferenceEquals(gen51Session, gen51ScopedOnSession.Gen51Session));
      Note(Gen51Stats<Gen51Command>.Seen, Gen51Stats<Gen51Command>.DisposedAtEntry, Gen51Stats<Gen51Command>.Same, gen51Command.Id, Gen51Stats<Gen51Command>.AsyncDisposeCount, ReferenceEquals(gen51Command, gen51CommandBag.InnerGen51Command));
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
      Gen51Stats<Gen51Command>.Seen.Count.ShouldBe(1);
      Gen51Stats<Gen51Command>.NextId.ShouldBe(1);
      Gen51Stats<Gen51Command>.Seen[0].ShouldBe(1);
      Gen51Stats<Gen51Session>.Seen.Count.ShouldBe(1);
      Gen51Stats<Gen51Session>.Same.ShouldBe([true]);
      Gen51Stats<Gen51Session>.AsyncDisposeCount.ShouldBe(1);
      Gen51Stats<Gen51Session>.DisposeCount.ShouldBe(0);
      Gen51Stats<Gen51Scoped>.NextId.ShouldBe(1);
    }

    internal static void Note(List<int> seen, List<int> disposedAtEntry, List<bool> same, int id, int disposed, bool identical)
    {
      disposedAtEntry.Add(disposed);
      seen.Add(id);
      same.Add(identical);
    }
  }
}
