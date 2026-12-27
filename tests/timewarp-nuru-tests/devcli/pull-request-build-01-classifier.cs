#!/usr/bin/env -S dotnet --

#region Purpose
// Pins PullRequestBuildClassifier (task 595): every rule row ported from ganda's
// WorkflowChangeFilter.RequiresBuild, the repo additions and their protected
// roots, and every never-skip case of the one-call decision. Task 605 adds the
// rename case: a move out of source/ lists both paths and builds.
#endregion

#region Design
// - Default rule rows port ganda's WorkflowChangeFilter.RequiresBuild cases; repo additions come from dev.jsonc
//   pullRequestBuild.
// - A move out of source/ lists both paths and builds.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class PullRequestBuildClassifierTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PullRequestBuildClassifierTests>();

  private const string BaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
  private const string HeadSha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

  public static async Task Empty_diff_does_not_require_a_build()
  {
    PullRequestBuildClassifier.RequiresBuild([]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Declared_non_build_trees_skip()
  {
    PullRequestBuildClassifier.RequiresBuild(["kanban/task.md"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["documentation/readme.md"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["assets/logo.png"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["notes/a.txt"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild([".github/CODEOWNERS"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["documentation/readme.md", ".gitignore"]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Github_workflows_build()
  {
    PullRequestBuildClassifier.RequiresBuild([".github/workflows/workflow.yml"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([".github/workflows"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Local_github_actions_always_build()
  {
    PullRequestBuildClassifier.RequiresBuild([".github/actions/setup-dotnet/action.yml"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([".github/actions"]).ShouldBeTrue();
    PullRequestBuildConfig pullRequestBuildConfig = new() { NonBuildPaths = [".github/**"] };
    PullRequestBuildClassifier.RequiresBuild([".github/actions/setup-dotnet/readme.md"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([".github/actions-extra/readme.md"]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Gitignore_anywhere_skips()
  {
    PullRequestBuildClassifier.RequiresBuild([".gitignore"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["samples/.gitignore"]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Markdown_outside_build_roots_skips()
  {
    PullRequestBuildClassifier.RequiresBuild(["readme.md"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["samples/overview.md"]).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["CHANGELOG.MD"]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Build_roots_build_including_markdown()
  {
    PullRequestBuildClassifier.RequiresBuild(["source/readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["./source/readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["source\\readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["tests/readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["tools/readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["msbuild/readme.md"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["source/app/role-reviewer.md"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Editorconfig_builds()
  {
    PullRequestBuildClassifier.RequiresBuild([".editorconfig"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["nested/.editorconfig"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Anything_else_builds()
  {
    PullRequestBuildClassifier.RequiresBuild(["source-notes/a.cs"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["install-ganda.cs"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["app.slnx"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["src/app.csproj"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["Directory.Build.targets"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["global.json"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["kanban"]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([""]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task One_build_path_among_non_build_paths_builds()
  {
    PullRequestBuildClassifier.RequiresBuild(["kanban/task.md", "source/a.cs"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Build_paths_override_default_non_build_paths()
  {
    PullRequestBuildConfig pullRequestBuildConfig = new() { BuildPaths = ["readme.md", "assets/logo.png", "documentation/api/"] };
    PullRequestBuildClassifier.RequiresBuild(["readme.md"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["assets/logo.png"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["documentation/api/x.md"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["assets/mascot/a.png"], pullRequestBuildConfig).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["samples/readme.md"], pullRequestBuildConfig).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Non_build_paths_add_trees_and_files()
  {
    PullRequestBuildConfig pullRequestBuildConfig = new() { NonBuildPaths = ["skills/**", ".agent/", ".claude", "./scratch.txt"] };
    PullRequestBuildClassifier.RequiresBuild(["skills/tw-nuru-verify/probes/a.cs"], pullRequestBuildConfig).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild([".agent/AGENTS.md", ".claude/settings.json"], pullRequestBuildConfig).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["scratch.txt"], pullRequestBuildConfig).ShouldBeFalse();
    PullRequestBuildClassifier.RequiresBuild(["skills-extra/a.cs"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["nested/scratch.txt"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["skills/a.cs"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Non_build_paths_cannot_cover_protected_paths()
  {
    PullRequestBuildConfig pullRequestBuildConfig = new()
    {
      NonBuildPaths = ["source/**", "tests", "tools/", "msbuild/**", ".github/workflows/**", ".editorconfig", "nested/"]
    };
    PullRequestBuildClassifier.RequiresBuild(["source/a.cs"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["tests/a.cs"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["tools/dev-cli/dev.cs"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["msbuild/a.targets"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([".github/workflows/workflow.yml"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([".editorconfig"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["nested/.editorconfig"], pullRequestBuildConfig).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild(["nested/a.cs"], pullRequestBuildConfig).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Repo_config_reads_pull_request_build()
  {
    RepoConfig repoConfig = RepoConfigService.Parse("""
      {
        // comment
        "pullRequestBuild": {
          "buildPaths": ["readme.md"],
          "nonBuildPaths": ["skills/**"],
        }
      }
      """);
    repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
    repoConfig.PullRequestBuildConfig.BuildPaths.ShouldBe(["readme.md"]);
    repoConfig.PullRequestBuildConfig.NonBuildPaths.ShouldBe(["skills/**"]);
    await Task.CompletedTask;
  }

  public static async Task Event_json_reads_base_and_head()
  {
    PullRequestBuildClassifier.TryReadPullRequestShas(EventJson(BaseSha, HeadSha), out string baseSha, out string headSha)
      .ShouldBeTrue();
    baseSha.ShouldBe(BaseSha);
    headSha.ShouldBe(HeadSha);
    PullRequestBuildClassifier.TryReadPullRequestShas("{}", out _, out _).ShouldBeFalse();
    PullRequestBuildClassifier.TryReadPullRequestShas("[]", out _, out _).ShouldBeFalse();
    PullRequestBuildClassifier.TryReadPullRequestShas("not json", out _, out _).ShouldBeFalse();
    PullRequestBuildClassifier.TryReadPullRequestShas(null, out _, out _).ShouldBeFalse();
    PullRequestBuildClassifier.TryReadPullRequestShas(EventJson("not-a-sha", HeadSha), out _, out _).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Push_release_dispatch_and_local_runs_build()
  {
    string root = Directory.GetCurrentDirectory();
    foreach (string? eventName in new[] { "push", "release", "workflow_dispatch", "pull_request_target", null, "" })
    {
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(root, eventName, "/nonexistent/event.json", null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue(eventName ?? "(null)");
      pullRequestBuildDecision.Message.ShouldContain("Full build");
    }
  }

  public static async Task Missing_or_unreadable_event_builds()
  {
    string root = Directory.GetCurrentDirectory();
    (await PullRequestBuildClassifier.DecideAsync(root, "pull_request", null, null)).RequiresBuild.ShouldBeTrue();
    (await PullRequestBuildClassifier.DecideAsync(root, "pull_request", "", null)).RequiresBuild.ShouldBeTrue();

    DirectoryInfo workDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-event-");
    try
    {
      string missing = Path.Combine(workDirectoryInfo.FullName, "missing.json");
      PullRequestBuildDecision noFilePullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(root, "pull_request", missing, null);
      noFilePullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      noFilePullRequestBuildDecision.Message.ShouldContain("could not be read");

      string malformed = Path.Combine(workDirectoryInfo.FullName, "malformed.json");
      await File.WriteAllTextAsync(malformed, "{ not json");
      (await PullRequestBuildClassifier.DecideAsync(root, "pull_request", malformed, null)).RequiresBuild.ShouldBeTrue();

      string noShas = Path.Combine(workDirectoryInfo.FullName, "no-shas.json");
      await File.WriteAllTextAsync(noShas, """{"pull_request":{}}""");
      PullRequestBuildDecision noShaPullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(root, "pull_request", noShas, null);
      noShaPullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      noShaPullRequestBuildDecision.Message.ShouldContain("base.sha");
    }
    finally
    {
      workDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Failed_diff_builds()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-diff-");
    try
    {
      await CommitFileAsync(repoDirectoryInfo.FullName, "kanban/task.md", "a", "base");
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, BaseSha, HeadSha);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      pullRequestBuildDecision.Message.ShouldContain("git diff --name-only --no-renames");
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Invalid_config_entry_builds()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-config-");
    try
    {
      (string baseSha, string headSha) = await KanbanOnlyHistoryAsync(repoDirectoryInfo.FullName);
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, baseSha, headSha);
      foreach (string invalid in new[] { "**", "*.md", "", "docs/*/x" })
      {
        PullRequestBuildConfig pullRequestBuildConfig = new() { NonBuildPaths = [invalid] };
        PullRequestBuildDecision pullRequestBuildDecision =
          await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, pullRequestBuildConfig);
        pullRequestBuildDecision.RequiresBuild.ShouldBeTrue(invalid);
        pullRequestBuildDecision.Message.ShouldContain("pullRequestBuild");
      }
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Kanban_only_pull_request_skips()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-skip-");
    try
    {
      (string baseSha, string headSha) = await KanbanOnlyHistoryAsync(repoDirectoryInfo.FullName);
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, baseSha, headSha);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      pullRequestBuildDecision.Message.ShouldStartWith(PullRequestBuildClassifier.SkipMessage);
      pullRequestBuildDecision.ChangedPaths.ShouldBe(["kanban/task.md"]);
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Empty_pull_request_diff_skips()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-empty-");
    try
    {
      await CommitFileAsync(repoDirectoryInfo.FullName, "source/a.cs", "class A {}", "base");
      string head = await HeadAsync(repoDirectoryInfo.FullName);
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, head, head);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      pullRequestBuildDecision.ChangedPaths.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Source_pull_request_builds()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-source-");
    try
    {
      await CommitFileAsync(repoDirectoryInfo.FullName, "kanban/task.md", "a", "base");
      string baseSha = await HeadAsync(repoDirectoryInfo.FullName);
      await CommitFileAsync(repoDirectoryInfo.FullName, "source/a.cs", "class A {}", "source");
      string headSha = await HeadAsync(repoDirectoryInfo.FullName);
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, baseSha, headSha);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      pullRequestBuildDecision.Message.ShouldContain("source/a.cs");
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Rename_out_of_source_lists_both_paths_and_builds()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-rename-");
    try
    {
      await CommitFileAsync(repoDirectoryInfo.FullName, "source/a.cs", "class A {}", "base");
      string baseSha = await HeadAsync(repoDirectoryInfo.FullName);
      Directory.CreateDirectory(Path.Combine(repoDirectoryInfo.FullName, "documentation"));
      CommandOutput moveCommandOutput = await GitAsync(repoDirectoryInfo.FullName, "mv", "source/a.cs", "documentation/a.cs");
      moveCommandOutput.ExitCode.ShouldBe(0, moveCommandOutput.Stderr);
      await CommitStagedAsync(repoDirectoryInfo.FullName, "move");
      string headSha = await HeadAsync(repoDirectoryInfo.FullName);

      IReadOnlyList<string>? changed =
        await PullRequestBuildClassifier.ListChangedPathsAsync(repoDirectoryInfo.FullName, baseSha, headSha);
      changed.ShouldNotBeNull();
      changed.ShouldBe(["documentation/a.cs", "source/a.cs"], ignoreOrder: true);

      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, baseSha, headSha);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      pullRequestBuildDecision.Message.ShouldContain("source/a.cs");
      pullRequestBuildDecision.ChangedPaths.ShouldBe(["documentation/a.cs", "source/a.cs"], ignoreOrder: true);
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Build_path_addition_builds_end_to_end()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("pr-build-readme-");
    try
    {
      await CommitFileAsync(repoDirectoryInfo.FullName, "readme.md", "a", "base");
      string baseSha = await HeadAsync(repoDirectoryInfo.FullName);
      await CommitFileAsync(repoDirectoryInfo.FullName, "readme.md", "b", "readme");
      string headSha = await HeadAsync(repoDirectoryInfo.FullName);
      string eventPath = await WriteEventAsync(repoDirectoryInfo.FullName, baseSha, headSha);

      (await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, null))
        .RequiresBuild.ShouldBeFalse();
      PullRequestBuildConfig pullRequestBuildConfig = new() { BuildPaths = ["readme.md"] };
      (await PullRequestBuildClassifier.DecideAsync(repoDirectoryInfo.FullName, "pull_request", eventPath, pullRequestBuildConfig))
        .RequiresBuild.ShouldBeTrue();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  private static string EventJson(string baseSha, string headSha) =>
    "{\"pull_request\":{\"base\":{\"sha\":\"" + baseSha + "\"},\"head\":{\"sha\":\"" + headSha + "\"}}}";

  private static async Task<string> WriteEventAsync(string root, string baseSha, string headSha)
  {
    string path = Path.Combine(root, ".git", "test-event.json");
    await File.WriteAllTextAsync(path, EventJson(baseSha, headSha));
    return path;
  }

  private static async Task<(string BaseSha, string HeadSha)> KanbanOnlyHistoryAsync(string root)
  {
    await CommitFileAsync(root, "kanban/task.md", "a", "base");
    string baseSha = await HeadAsync(root);
    await CommitFileAsync(root, "kanban/task.md", "b", "kanban");
    return (baseSha, await HeadAsync(root));
  }

  private static async Task CommitFileAsync(string root, string relativePath, string content, string message)
  {
    string fullPath = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    await File.WriteAllTextAsync(fullPath, content);
    if (!Directory.Exists(Path.Combine(root, ".git")))
    {
      (await GitAsync(root, "init", "-b", "master")).ExitCode.ShouldBe(0);
    }

    (await GitAsync(root, "add", relativePath)).ExitCode.ShouldBe(0);
    await CommitStagedAsync(root, message);
  }

  private static async Task CommitStagedAsync(string root, string message)
  {
    CommandOutput commitCommandOutput = await GitAsync(
      root,
      "-c", "user.email=dev@example.com",
      "-c", "user.name=dev",
      "-c", "commit.gpgsign=false",
      "-c", "core.hooksPath=/dev/null",
      "commit", "-m", message);
    commitCommandOutput.ExitCode.ShouldBe(0, commitCommandOutput.Stderr);
  }

  private static async Task<string> HeadAsync(string root)
  {
    CommandOutput headCommandOutput = await GitAsync(root, "rev-parse", "HEAD");
    headCommandOutput.ExitCode.ShouldBe(0, headCommandOutput.Stderr);
    return headCommandOutput.Stdout.Trim();
  }

  private static Task<CommandOutput> GitAsync(string root, params string[] args) =>
    Shell.Builder("git")
      .WithArguments(args)
      .WithWorkingDirectory(root)
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);
}

}
