#!/usr/bin/env -S dotnet --

#region Purpose
// Pins source-gen DI of a parameterized-constructor service declared in a nested namespace (ganda pattern).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Zana.Kanban
{
  public interface IWorkspaceService
  {
    string GetPath();
  }

  public class WorkspaceService : IWorkspaceService
  {
    public string GetPath() => "/tmp";
  }

  public interface IKanbanService
  {
    string GetStatus();
  }

  public class KanbanService : IKanbanService
  {
    private readonly IWorkspaceService _workspaceService;

    public KanbanService(IWorkspaceService workspaceService)
    {
      _workspaceService = workspaceService;
    }

    public string GetStatus() => $"Workspace: {_workspaceService.GetPath()}";
  }
}

namespace TimeWarp.Nuru.Tests.Generator.ParameterizedServiceConstructor
{
  using TimeWarp.Zana.Kanban;

  [TestTag("generator")]
  [TestTag("DI")]
  [TestTag("Issue175")]
  public class NestedNamespaceSingletonTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NestedNamespaceSingletonTests>();

    public static async Task Should_resolve_singleton_in_nested_namespace()
    {
      using TestTerminal testTerminal = new();

#pragma warning disable NURU056 // Singleton depends on Transient; this test resolves that registration
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(services =>
        {
          services.AddTransient<IWorkspaceService, WorkspaceService>();
          services.AddSingleton<IKanbanService, KanbanService>();
        })
        .Map("status")
          .WithHandler((IKanbanService kanban) => kanban.GetStatus())
          .AsQuery()
          .Done()
        .Build();
#pragma warning restore NURU056

      int exitCode = await nuruApp.RunAsync(["status"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Workspace: /tmp").ShouldBeTrue();
    }
  }
}