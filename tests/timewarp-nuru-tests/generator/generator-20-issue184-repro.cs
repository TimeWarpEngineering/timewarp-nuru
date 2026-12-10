#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test reproducing the exact scenario from GitHub issue 184.
#endregion

#pragma warning disable CA1819 // Properties should not return arrays
#pragma warning disable CA1725 // Parameter names should match base declaration
#pragma warning disable CA1849 // Call async methods when async method
#pragma warning disable CA1062 // Validate arguments of public methods
#pragma warning disable RCS1248 // Use pattern matching to check for null

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Issue184
{
  [TestTag("Generator")]
  [TestTag("Issue184")]
  public class Issue184ReproTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Issue184ReproTests>();

    public static async Task FilterByRepoGroupBase_StripsRepoPrefix()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(RepoGroupBase))
        .Build();

      int exitCode = await nuruApp.RunAsync(["base", "sync"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Syncing base branch...").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["repo", "base", "sync"]);

      exitCode.ShouldBe(1);
    }
  }
}

[NuruRouteGroup("repo")]
public abstract class RepoGroupBase;

[NuruRouteGroup("base")]
public abstract class RepoBaseGroupBase : RepoGroupBase;

[NuruRoute("sync", Description = "Sync/update the base branch")]
public sealed class RepoBaseSyncCommand : RepoBaseGroupBase, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<RepoBaseSyncCommand, Unit>
  {
    public ValueTask<Unit> Handle(RepoBaseSyncCommand command, CancellationToken ct)
    {
      terminal.WriteLine("Syncing base branch...");
      return Unit.ValueTask;
    }
  }
}
