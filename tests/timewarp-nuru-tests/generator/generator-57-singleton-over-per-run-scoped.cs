#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that a singleton injecting a Scoped service that injects a command-scoped service gets its own copy,
// so it never keeps an instance the run disposes.
#endregion

#region Design
// Each run's handler holder carries that run's token, which is live during the handler and disposed when the run ends.
// The singleton keeps its own holder: never a run's instance, never a disposed token.
#endregion

#pragma warning disable CA1063 // Probes only record Dispose calls.
#pragma warning disable CA1816

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.SingletonOverPerRunScoped
{
using Microsoft.Extensions.DependencyInjection;

public interface IG57Token
{
  int Id { get; }

  bool IsDisposed { get; }
}

public interface IG57Holder
{
  IG57Token G57Token { get; }
}

public interface IG57Root
{
  IG57Holder G57Holder { get; }
}

public sealed class G57Token : IG57Token, IDisposable
{
  private static int NextId;

  public int Id { get; } = Interlocked.Increment(ref NextId);

  public bool IsDisposed { get; private set; }

  public void Dispose() => IsDisposed = true;
}

public sealed class G57Holder(IG57Token g57Token) : IG57Holder
{
  public IG57Token G57Token { get; } = g57Token;
}

public sealed class G57Root(IG57Holder g57Holder) : IG57Root
{
  public IG57Holder G57Holder { get; } = g57Holder;
}

public sealed record G57Seen(IG57Root G57Root, IG57Holder G57Holder, IG57Token G57Token, bool TokenDisposed, bool RootTokenDisposed);

internal static class G57Handlers
{
  internal static readonly List<G57Seen> Seen = [];

  internal static string Go(IG57Root g57Root, IG57Holder g57Holder, IG57Token g57Token)
  {
    Seen.Add(new G57Seen(g57Root, g57Holder, g57Token, g57Token.IsDisposed, g57Root.G57Holder.G57Token.IsDisposed));
    return "go";
  }

  internal static void Register(IServiceCollection serviceCollection)
  {
    serviceCollection.AddCommandScoped<IG57Token, G57Token>();
    serviceCollection.AddScoped<IG57Holder, G57Holder>();
#pragma warning disable NURU056 // The singleton outlives the per-run holder on purpose: this is the case under test.
    serviceCollection.AddSingleton<IG57Root, G57Root>();
#pragma warning restore NURU056
  }
}

[TestTag("Generator")]
[TestTag("DI")]
public class SingletonOverPerRunScopedTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SingletonOverPerRunScopedTests>();

  public static async Task Should_give_each_run_live_per_run_services_and_keep_the_singleton_off_them()
  {
    G57Handlers.Seen.Clear();
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .ConfigureServices(G57Handlers.Register)
      .Map("g57-go").WithHandler(G57Handlers.Go).AsQuery().Done()
      .Build();

    (await nuruApp.ExecuteAsync(["g57-go"])).ShouldBe(0);
    (await nuruApp.ExecuteAsync(["g57-go"])).ShouldBe(0);

    G57Handlers.Seen.Count.ShouldBe(2);
    G57Seen firstG57Seen = G57Handlers.Seen[0];
    G57Seen secondG57Seen = G57Handlers.Seen[1];

    firstG57Seen.G57Holder.G57Token.ShouldBeSameAs(firstG57Seen.G57Token);
    secondG57Seen.G57Holder.G57Token.ShouldBeSameAs(secondG57Seen.G57Token);
    firstG57Seen.TokenDisposed.ShouldBeFalse();
    secondG57Seen.TokenDisposed.ShouldBeFalse();

    secondG57Seen.G57Token.Id.ShouldNotBe(firstG57Seen.G57Token.Id);
    secondG57Seen.G57Holder.ShouldNotBeSameAs(firstG57Seen.G57Holder);
    firstG57Seen.G57Token.IsDisposed.ShouldBeTrue();

    secondG57Seen.G57Root.ShouldBeSameAs(firstG57Seen.G57Root);
    firstG57Seen.G57Root.G57Holder.ShouldNotBeSameAs(firstG57Seen.G57Holder);
    firstG57Seen.G57Root.G57Holder.G57Token.ShouldNotBeSameAs(firstG57Seen.G57Token);
    firstG57Seen.RootTokenDisposed.ShouldBeFalse();
    secondG57Seen.RootTokenDisposed.ShouldBeFalse();
  }
}
}
