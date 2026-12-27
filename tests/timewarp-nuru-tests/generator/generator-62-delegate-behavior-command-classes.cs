#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that two apps in one file with behaviors on delegate routes generate correctly named command classes.
#endregion

#region Design
// The interfaces expose bound route properties to the behavior without reflection.
// Each app must supply its own command class even when route indices coincide.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.DelegateBehaviorCommandClasses
{
using System.Collections.ObjectModel;

[TestTag("Generator")]
public class DelegateBehaviorCommandClassTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DelegateBehaviorCommandClassTests>();

  public static async Task Should_compile_and_dispatch_two_apps_with_behaviors_on_delegate_routes()
  {
    DbcTrace.CommandsCollection.Clear();

    using TestTerminal greetTestTerminal = new();
    NuruApp greetNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(greetTestTerminal)
      .AddBehavior(typeof(DbcTraceBehavior))
      .Map("dbc-greet {name}")
        .Implements<IDbcGreet>(static _ => { })
        .WithHandler((string name) => $"hello {name}").AsQuery().Done()
      .Build();

    using TestTerminal deployTestTerminal = new();
    NuruApp deployNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(deployTestTerminal)
      .AddBehavior(typeof(DbcTraceBehavior))
      .Map("dbc-deploy {env} --replicas {replicas:int}")
        .Implements<IDbcDeploy>(static _ => { })
        .WithHandler((string env, int replicas) => $"deploy {env} x{replicas}").AsCommand().Done()
      .Map("dbc-status")
        .WithHandler(() => "ok").AsQuery().Done()
      .Build();

    int greetExit = await greetNuruApp.RunAsync(["dbc-greet", "ada"]);
    int deployExit = await deployNuruApp.RunAsync(["dbc-deploy", "prod", "--replicas", "3"]);
    int statusExit = await deployNuruApp.RunAsync(["dbc-status"]);

    greetExit.ShouldBe(0);
    deployExit.ShouldBe(0);
    statusExit.ShouldBe(0);
    greetTestTerminal.Output.ShouldContain("hello ada");
    deployTestTerminal.Output.ShouldContain("deploy prod x3");
    deployTestTerminal.Output.ShouldContain("ok");

    DbcTrace.CommandsCollection.Count.ShouldBe(3);
    DbcTrace.CommandsCollection[0].ShouldBe("dbc-greet {name}|Name=ada");
    DbcTrace.CommandsCollection[1].ShouldBe("dbc-deploy {env} --replicas {replicas:int}|Env=prod,Replicas=3");
    DbcTrace.CommandsCollection[2].ShouldBe("dbc-status|");
  }
}

public interface IDbcGreet
{
  string Name { get; }
}

public interface IDbcDeploy
{
  string Env { get; }
  int Replicas { get; }
}

public static class DbcTrace
{
  public static Collection<string> CommandsCollection { get; } = [];
}

public sealed class DbcTraceBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(behaviorContext);
    ArgumentNullException.ThrowIfNull(proceed);

    string properties = behaviorContext.Command switch
    {
      IDbcGreet dbcGreet => $"Name={dbcGreet.Name}",
      IDbcDeploy dbcDeploy => $"Env={dbcDeploy.Env},Replicas={dbcDeploy.Replicas}",
      object command when command.GetType().Name == behaviorContext.CommandTypeName => "",
      _ => throw new InvalidOperationException($"Unexpected command for {behaviorContext.CommandName}")
    };
    DbcTrace.CommandsCollection.Add($"{behaviorContext.CommandName}|{properties}");

    await proceed();
  }
}

}
