#!/usr/bin/env -S dotnet --

#region Purpose
// Pins DiscoverEndpoints(typeof(...)) group filtering, which enables subset publishing of a CLI.
#endregion

#region Design
// Filtering by a group type includes all descendants, and multiple types combine with OR.
// Filtering strips the filtered group's parent prefixes (testapp kanban add becomes kanban add); the full path no longer matches.
// Ungrouped endpoints are excluded while a filter is active; filtering by a type with no endpoints yields an empty CLI.
// Should_include_all_when_no_filter is STANDALONE ONLY: unfiltered DiscoverEndpoints() is global in the CI multi-mode
// compilation, so that app would pick up every other test file's endpoints (route collisions, unregistered services).
// It is exercised by the second phase of run-ci-tests.cs and by running this file directly.
#endregion

#pragma warning disable CA1819 // Properties should not return arrays
#pragma warning disable CA1725 // Parameter names should match base declaration
#pragma warning disable CA1849 // Call async methods when in async method
#pragma warning disable CA1062 // Validate arguments of public methods
#pragma warning disable RCS1248 // Use pattern matching to check for null

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.GroupFiltering
{
  [TestTag("Generator")]
  [TestTag("GroupFiltering")]
  public class GroupFilteringTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<GroupFilteringTests>();

    public static async Task FilterByType_RemovesWholePrefixesAndSkipsUnprefixedBases()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(FilterRemoteGroup), typeof(TestGitGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["remote", "show"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Remote shown").ShouldBeTrue();

      exitCode = await nuruApp.RunAsync(["git", "commit", "-m", "filtered"]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Committed: filtered").ShouldBeTrue();
    }

    public static async Task FilterBySingleType_IncludesDescendants()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(TestKanbanGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["kanban", "add", "Test Task"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Added: Test Task").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["kanban", "list"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Kanban list").ShouldBeTrue();
    }

    public static async Task FilterByMultipleTypes_IncludesBothGroups()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(TestKanbanGroup), typeof(TestGitGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["kanban", "add", "Task"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Added: Task").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["git", "commit", "-m", "test message"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Committed: test message").ShouldBeTrue();
    }

    public static async Task FilterByType_StripsParentPrefix()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(TestKanbanGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["kanban", "add", "Stripped Prefix"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Added: Stripped Prefix").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["testapp", "kanban", "add", "Wont Work"]);

      exitCode.ShouldBe(1);
    }

    public static async Task FilterByRootType_StripsRootPrefix()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(TestTopGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["kanban", "add", "Root Filter Test"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Added: Root Filter Test").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["testapp", "kanban", "add", "Wont Work"]);

      exitCode.ShouldBe(1);
    }

    public static async Task FilterActive_ExcludesUngrouped()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(TestKanbanGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["ungrouped"]);

      exitCode.ShouldBe(1);
    }

#if !JARIBU_MULTI
    public static async Task NoFilter_IncludesAll()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints()
        .Build();

      int exitCode = await nuruApp.RunAsync(["testapp", "kanban", "add", "No Filter"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Added: No Filter").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["ungrouped"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Ungrouped command executed").ShouldBeTrue();

      testTerminal.ClearOutput();
      exitCode = await nuruApp.RunAsync(["testapp", "git", "commit", "-m", "all"]); exitCode.ShouldBe(0);
      testTerminal.OutputContains("Committed: all").ShouldBeTrue();
    }
#endif

    public static async Task FilterByNonExistentType_ReturnsEmpty()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .DiscoverEndpoints(typeof(NonExistentGroup))
        .Build();

      int exitCode = await nuruApp.RunAsync(["testapp", "kanban", "add", "test"]);

      exitCode.ShouldBe(1);

      exitCode = await nuruApp.RunAsync(["ungrouped"]);

      exitCode.ShouldBe(1);
    }
  }
}

[NuruRouteGroup("testapp")]
public abstract class TestTopGroup;

[NuruRouteGroup("kanban")]
public abstract class TestKanbanGroup : TestTopGroup;

public abstract class UnprefixedGitBase : TestTopGroup;

[NuruRouteGroup("git")]
public abstract class TestGitGroup : UnprefixedGitBase;

[NuruRouteGroup("source control")]
public abstract class FilterSourceControlGroup;

[NuruRouteGroup("remote")]
public abstract class FilterRemoteGroup : FilterSourceControlGroup;

[NuruRoute("show")]
public sealed class FilterRemoteShowCommand : FilterRemoteGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<FilterRemoteShowCommand, Unit>
  {
    public ValueTask<Unit> Handle(FilterRemoteShowCommand command, CancellationToken ct)
    {
      terminal.WriteLine("Remote shown");
      return Unit.ValueTask;
    }
  }
}

[NuruRouteGroup("nonexistent")]
public abstract class NonExistentGroup;

[NuruRoute("add", Description = "Add a kanban task")]
public sealed class KanbanAddCommand : TestKanbanGroup, ICommand<Unit>
{
  [Parameter(Description = "Task name")]
  public string Name { get; set; } = string.Empty;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<KanbanAddCommand, Unit>
  {
    public ValueTask<Unit> Handle(KanbanAddCommand command, CancellationToken ct)
    {
      terminal.WriteLine($"Added: {command.Name}");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("list", Description = "List kanban tasks")]
public sealed class KanbanListCommand : TestKanbanGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<KanbanListCommand, Unit>
  {
    public ValueTask<Unit> Handle(KanbanListCommand command, CancellationToken ct)
    {
      terminal.WriteLine("Kanban list");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("commit", Description = "Commit changes")]
public sealed class GitCommitCommand : TestGitGroup, ICommand<Unit>
{
  [Option("message", "m", Description = "Commit message")]
  public string Message { get; set; } = string.Empty;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<GitCommitCommand, Unit>
  {
    public ValueTask<Unit> Handle(GitCommitCommand command, CancellationToken ct)
    {
      terminal.WriteLine($"Committed: {command.Message}");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("ungrouped", Description = "Ungrouped test command")]
public sealed class UngroupedCommand : ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<UngroupedCommand, Unit>
  {
    public ValueTask<Unit> Handle(UngroupedCommand command, CancellationToken ct)
    {
      terminal.WriteLine("Ungrouped command executed");
      return Unit.ValueTask;
    }
  }
}
