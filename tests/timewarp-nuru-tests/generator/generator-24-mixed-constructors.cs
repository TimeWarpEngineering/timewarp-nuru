#!/usr/bin/env -S dotnet --

#region Purpose
// Pins source-gen DI of services with both parameterless and parameterized constructors.
#endregion

#region Design
// With both a parameterless and a parameterized constructor the generator uses the parameterless one it finds first.
// The test only checks that the generated code compiles; actual behavior depends on constructor selection.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen24MixedConstructors
{
  using TestTerminal = TimeWarp.Terminal.TestTerminal;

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
  private readonly IWorkspaceService? _workspaceService;

  public KanbanService()
  {
    _workspaceService = null;
  }

  public KanbanService(IWorkspaceService workspaceService)
  {
    _workspaceService = workspaceService;
  }

  public string GetStatus() => _workspaceService is null
    ? "No workspace"
    : $"Workspace: {_workspaceService.GetPath()}";
}

  [TestTag("generator")]
  [TestTag("DI")]
  [TestTag("Issue175")]
  public class MixedConstructorTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MixedConstructorTests>();

    public static async Task Should_resolve_service_with_both_constructors()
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
    }
  }
}