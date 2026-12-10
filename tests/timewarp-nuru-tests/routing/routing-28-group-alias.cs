#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for GitHub issue #178: [NuruRouteAlias] on a group base class must propagate to derived
// commands.
#endregion

#region Design
// ═══════════════════════════════════════════════════════════════════════════════
// REGRESSION TEST: GitHub Issue #178
// ═══════════════════════════════════════════════════════════════════════════════
//
// PURPOSE: Verify [NuruRouteAlias] attribute propagates from group base classes
// to derived commands.
//
// BUG DESCRIPTION:
// When [NuruRouteAlias] is defined on a base class with [NuruRouteGroup],
// the alias does not work for commands that inherit from that group.
//
// Example:
//   [NuruRouteGroup("workspace")]
//   [NuruRouteAlias("ws")]
//   public abstract class WorkspaceGroupBase { }
//
//   [NuruRoute("info")]
//   public sealed class WorkspaceInfoCommand : WorkspaceGroupBase, ICommand<Unit> { }
//
// Expected: "workspace info" and "ws info" both work
// Actual (bug): only "workspace info" works, "ws info" returns "Unknown command"
//
// ═══════════════════════════════════════════════════════════════════════════════
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.Issue178
{

[TestTag("Routing")]
[TestTag("Issue178")]
public class GroupAliasTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<GroupAliasTests>();

  public static async Task Should_match_command_with_direct_alias_bye()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178GoodbyeCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-bye"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_match_command_with_direct_alias_cya()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178GoodbyeCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-cya"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_match_workspace_info_without_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178WorkspaceInfoCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-workspace", "info"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Workspace info").ShouldBeTrue();
  }

  public static async Task Should_match_workspace_info_with_group_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178WorkspaceInfoCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-ws", "info"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Workspace info").ShouldBeTrue();
  }

  public static async Task Should_match_workspace_info_with_second_group_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178WorkspaceInfoCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-work", "info"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Workspace info").ShouldBeTrue();
  }

  public static async Task Should_match_nested_workspace_repo_info_without_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178RepoInfoCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-workspace", "repo", "info"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Repo info").ShouldBeTrue();
  }

  public static async Task Should_match_nested_workspace_repo_info_with_parent_alias()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue178RepoInfoCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue178-ws", "repo", "info"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Repo info").ShouldBeTrue();
  }
}

[NuruRoute("issue178-goodbye", Description = "Say goodbye")]
[NuruRouteAlias("issue178-bye", "issue178-cya")]
public sealed class Issue178GoodbyeCommand : ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue178GoodbyeCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue178GoodbyeCommand command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync("Goodbye!").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("issue178-workspace")]
[NuruRouteAlias("issue178-ws", "issue178-work")]
public abstract class Issue178WorkspaceGroup;

[NuruRoute("info", Description = "Show workspace info")]
public sealed class Issue178WorkspaceInfoCommand : Issue178WorkspaceGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue178WorkspaceInfoCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue178WorkspaceInfoCommand command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync("Workspace info").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("repo")]
public abstract class Issue178RepoGroup : Issue178WorkspaceGroup;

[NuruRoute("info", Description = "Show repo info")]
public sealed class Issue178RepoInfoCommand : Issue178RepoGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue178RepoInfoCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue178RepoInfoCommand command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync("Repo info").ConfigureAwait(false);
      return default;
    }
  }
}

}
