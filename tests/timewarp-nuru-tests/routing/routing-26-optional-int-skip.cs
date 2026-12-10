#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for GitHub issue #152: an unmatched optional int option must skip to the next route, not
// error.
#endregion

#region Design
// ═══════════════════════════════════════════════════════════════════════════════
// REGRESSION TEST: GitHub Issue #152
// ═══════════════════════════════════════════════════════════════════════════════
//
// PURPOSE: Verify the source generator correctly handles optional int options
// in [NuruRoute] endpoints and skips to next route when not matched.
//
// BUG DESCRIPTION:
// When running "repo setup", the router incorrectly errors with:
//   "Error: Invalid value '(missing)' for option '--days'. Expected: int"
// instead of skipping the "workspace commits" route and matching "repo setup".
//
// ROOT CAUSE:
// The generated code checks `if (flagFound && raw is null) goto skip;`
// but when flagFound is FALSE and raw is NULL, it still tries to TryParse(null)
// which fails, causing an error instead of a route skip.
//
// ═══════════════════════════════════════════════════════════════════════════════
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.Issue152
{

[TestTag("Routing")]
[TestTag("Issue152")]
public class OptionalIntSkipTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionalIntSkipTests>();

  public static async Task Should_skip_endpoint_route_with_optional_int_when_running_different_command()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue152WorkspaceCommitsCommand>()
      .Map<Issue152RepoSetupCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue152-repo", "setup"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Setting up repo").ShouldBeTrue();
    testTerminal.OutputContains("Error").ShouldBeFalse($"Should not contain error, got: {testTerminal.AllOutput}");
    testTerminal.ErrorContains("Error").ShouldBeFalse($"Should not contain error, got: {testTerminal.AllOutput}");
  }

  public static async Task Should_match_endpoint_route_with_optional_int_when_option_provided()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue152WorkspaceCommitsCommand>()
      .Map<Issue152RepoSetupCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue152-workspace", "commits", "--days", "7"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Showing commits from last 7 days").ShouldBeTrue();
  }

  public static async Task Should_use_default_when_optional_int_not_provided_on_matching_route()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue152WorkspaceCommitsCommand>()
      .Map<Issue152RepoSetupCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue152-workspace", "commits"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Showing commits from last 0 days").ShouldBeTrue();
  }
}

[NuruRouteGroup("issue152-workspace")]
public abstract class Issue152WorkspaceGroupBase;

[NuruRoute("commits", Description = "Show commits across workspace")]
public sealed class Issue152WorkspaceCommitsCommand : Issue152WorkspaceGroupBase, ICommand<Unit>
{
  [Option("days", "d", Description = "Show commits from last N days")]
  public int Days { get; set; }

  [Option("count", "n", Description = "Number of commits per repo")]
  public int Count { get; set; } = 3;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue152WorkspaceCommitsCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue152WorkspaceCommitsCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync($"Showing commits from last {command.Days} days").ConfigureAwait(false);
      await terminal.WriteLineAsync($"Count per repo: {command.Count}").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("issue152-repo")]
public abstract class Issue152RepoGroupBase;

[NuruRoute("setup", Description = "Configure repository")]
public sealed class Issue152RepoSetupCommand : Issue152RepoGroupBase, ICommand<Unit>
{
  [Option("dry-run", Description = "Preview changes")]
  public bool DryRun { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue152RepoSetupCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue152RepoSetupCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync($"Setting up repo (dry-run: {command.DryRun})").ConfigureAwait(false);
      return default;
    }
  }
}

}
