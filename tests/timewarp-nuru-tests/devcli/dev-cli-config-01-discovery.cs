#!/usr/bin/env -S dotnet --

#region Purpose
// Pins DevCliConfigLocator (task 630-002), the one rule RepoConfigService and
// PullRequestBuildClassifier share for which dev.jsonc a repo uses: .tools/devcli/dev.jsonc,
// else the legacy .timewarp/dev.jsonc, else defaults. Covers new only, legacy only, both
// present (identical and different), absent, a nested start directory, a linked worktree,
// a malformed selected file, and the classifier on each path and on a change that moves the
// config.
#endregion

#region Design
// - Each case builds a scratch repository under a temp directory. Locator-only cases mark the
//   root with an empty .git directory; classifier and worktree cases run real git.
// - Config files are written to the working tree and left untracked unless the case is about
//   the diff: the classifier reads the working-tree file, not a commit.
// - The event file lives outside the repository, because a linked worktree's .git is a file.
// - No environment variable or current directory is changed, so the file is safe in the
//   JARIBU_MULTI CI assembly.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevCliConfigDiscoveryTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevCliConfigDiscoveryTests>();

  private const string ToolsPath = ".tools/devcli/dev.jsonc";
  private const string LegacyPath = ".timewarp/dev.jsonc";

  private const string SkillsNonBuildJson = """
    {
      // skills are not built
      "pullRequestBuild": { "nonBuildPaths": ["skills/**"], },
    }
    """;

  private const string ReadmeBuildJson = """{ "pullRequestBuild": { "buildPaths": ["readme.md"] } }""";

  private const string CheckVersionJson = """{ "checkVersion": { "packages": ["Legacy.Package"] } }""";

  public static async Task Tools_only_is_selected()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-tools-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, ToolsPath, SkillsNonBuildJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
      devCliConfigLocation.RelativePath.ShouldBe(DevCliConfigLocator.PilotConfigRelativePath);
      devCliConfigLocation.ConfigPath.ShouldBe(FullPath(repoDirectoryInfo.FullName, ToolsPath));
      devCliConfigLocation.Diagnostic.ShouldBeNull();

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.NonBuildPaths.ShouldBe(["skills/**"]);
      testTerminal.ErrorOutput.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Legacy_only_is_selected()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-legacy-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Legacy);
      devCliConfigLocation.RelativePath.ShouldBe(DevCliConfigLocator.LegacyConfigRelativePath);
      devCliConfigLocation.ConfigPath.ShouldBe(FullPath(repoDirectoryInfo.FullName, LegacyPath));
      devCliConfigLocation.Diagnostic.ShouldBeNull();

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.NonBuildPaths.ShouldBe(["skills/**"]);
      testTerminal.ErrorOutput.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Absent_uses_defaults()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-absent-");
    try
    {
      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.None);
      devCliConfigLocation.RepoRoot.ShouldBe(repoDirectoryInfo.FullName);
      devCliConfigLocation.ConfigPath.ShouldBeNull();
      devCliConfigLocation.RelativePath.ShouldBeNull();
      devCliConfigLocation.Diagnostic.ShouldBeNull();

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldBeNull();
      repoConfig.CheckVersionConfig.ShouldBeNull();
      repoConfig.AttestationConfig.ShouldBeNull();
      testTerminal.ErrorOutput.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Identical_copies_select_tools_without_a_diagnostic()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-same-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, ToolsPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
      devCliConfigLocation.Diagnostic.ShouldBeNull();

      using TestTerminal testTerminal = new();
      await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      testTerminal.ErrorOutput.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Differing_copies_select_tools_diagnose_and_do_not_merge()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-differ-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, ToolsPath, ReadmeBuildJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, CheckVersionJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
      devCliConfigLocation.Diagnostic.ShouldNotBeNull();
      devCliConfigLocation.Diagnostic.ShouldContain(ToolsPath);
      devCliConfigLocation.Diagnostic.ShouldContain(LegacyPath);
      devCliConfigLocation.Diagnostic.ShouldContain("differ");

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.BuildPaths.ShouldBe(["readme.md"]);
      repoConfig.CheckVersionConfig.ShouldBeNull();
      testTerminal.ErrorContains(devCliConfigLocation.Diagnostic).ShouldBeTrue();
      testTerminal.Output.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Malformed_selected_file_keeps_the_parse_error()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-malformed-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, ToolsPath, "{ not json");
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);

      using TestTerminal testTerminal = new();
      RepoConfigService repoConfigService = new(testTerminal);
      await Should.ThrowAsync<System.Text.Json.JsonException>(() => repoConfigService.LoadAsync(repoDirectoryInfo.FullName).AsTask());
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Nested_start_directory_resolves_the_repository_root()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-nested-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);
      string nested = Path.Combine(repoDirectoryInfo.FullName, "source", "deep", "deeper");
      Directory.CreateDirectory(nested);
      WriteFile(repoDirectoryInfo.FullName, "source/" + ToolsPath, CheckVersionJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(nested);
      devCliConfigLocation.RepoRoot.ShouldBe(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Legacy);
      devCliConfigLocation.ConfigPath.ShouldBe(FullPath(repoDirectoryInfo.FullName, LegacyPath));

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(nested);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.NonBuildPaths.ShouldBe(["skills/**"]);
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Linked_worktree_resolves_its_own_root()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-worktree-");
    try
    {
      (string main, string worktree) = await CreateLinkedWorktreeAsync(parentDirectoryInfo.FullName);
      File.Exists(Path.Combine(worktree, ".git")).ShouldBeTrue();
      WriteFile(main, LegacyPath, CheckVersionJson);
      string nested = Path.Combine(worktree, "kanban", "deep");
      Directory.CreateDirectory(nested);

      DevCliConfigLocation emptyDevCliConfigLocation = DevCliConfigLocator.Locate(nested);
      emptyDevCliConfigLocation.RepoRoot.ShouldBe(worktree);
      emptyDevCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.None);

      WriteFile(worktree, ToolsPath, SkillsNonBuildJson);
      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(nested);
      devCliConfigLocation.RepoRoot.ShouldBe(worktree);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
      devCliConfigLocation.ConfigPath.ShouldBe(FullPath(worktree, ToolsPath));
      devCliConfigLocation.Diagnostic.ShouldBeNull();

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(nested);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.CheckVersionConfig.ShouldBeNull();
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_reads_each_config_path()
  {
    foreach (string configPath in new[] { ToolsPath, LegacyPath })
    {
      DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-");
      try
      {
        string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
        (string baseSha, string headSha) = await SkillsChangeHistoryAsync(root);
        string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);

        PullRequestBuildDecision noConfigPullRequestBuildDecision =
          await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
        noConfigPullRequestBuildDecision.RequiresBuild.ShouldBeTrue(configPath);

        WriteFile(root, configPath, SkillsNonBuildJson);
        PullRequestBuildDecision pullRequestBuildDecision =
          await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
        pullRequestBuildDecision.RequiresBuild.ShouldBeFalse(configPath);
        pullRequestBuildDecision.Message.ShouldStartWith(PullRequestBuildClassifier.SkipMessage);
      }
      finally
      {
        parentDirectoryInfo.Delete(recursive: true);
      }
    }
  }

  public static async Task Classifier_resolves_root_from_a_nested_directory()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-nested-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      (string baseSha, string headSha) = await SkillsChangeHistoryAsync(root);
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);
      WriteFile(root, ToolsPath, SkillsNonBuildJson);

      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(Path.Combine(root, "skills"), "pull_request", eventPath);
      pullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      pullRequestBuildDecision.ChangedPaths.ShouldBe(["skills/a.cs"]);
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_in_a_linked_worktree_reads_that_worktree()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-worktree-");
    try
    {
      (string main, string worktree) = await CreateLinkedWorktreeAsync(parentDirectoryInfo.FullName);
      string baseSha = await HeadAsync(worktree);
      await CommitFileAsync(worktree, "skills/a.cs", "class A {}", "skills");
      string headSha = await HeadAsync(worktree);
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);
      WriteFile(main, LegacyPath, SkillsNonBuildJson);

      (await PullRequestBuildClassifier.DecideFromRepositoryAsync(worktree, "pull_request", eventPath))
        .RequiresBuild.ShouldBeTrue();

      WriteFile(worktree, ToolsPath, SkillsNonBuildJson);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(Path.Combine(worktree, "skills"), "pull_request", eventPath);
      pullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_with_differing_copies_uses_tools_and_reports_it()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-differ-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      (string baseSha, string headSha) = await SkillsChangeHistoryAsync(root);
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);

      WriteFile(root, ToolsPath, SkillsNonBuildJson);
      WriteFile(root, LegacyPath, ReadmeBuildJson);
      PullRequestBuildDecision skipPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      skipPullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      skipPullRequestBuildDecision.Message.ShouldStartWith(PullRequestBuildClassifier.SkipMessage);
      skipPullRequestBuildDecision.Message.ShouldContain($"{ToolsPath} and {LegacyPath} both exist and differ");

      WriteFile(root, ToolsPath, ReadmeBuildJson);
      WriteFile(root, LegacyPath, SkillsNonBuildJson);
      PullRequestBuildDecision buildPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      buildPullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      buildPullRequestBuildDecision.Message.ShouldContain("skills/a.cs");
      buildPullRequestBuildDecision.Message.ShouldContain("differ");
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_malformed_selected_file_builds_and_names_it()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-malformed-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      (string baseSha, string headSha) = await SkillsChangeHistoryAsync(root);
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);

      WriteFile(root, LegacyPath, "{ not json");
      PullRequestBuildDecision legacyPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      legacyPullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      legacyPullRequestBuildDecision.Message.ShouldStartWith($"{LegacyPath} could not be read");

      WriteFile(root, ToolsPath, "{ not json");
      PullRequestBuildDecision toolsPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      toolsPullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      toolsPullRequestBuildDecision.Message.ShouldStartWith($"{ToolsPath} could not be read");
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Moving_the_config_builds()
  {
    PullRequestBuildClassifier.RequiresBuild([LegacyPath]).ShouldBeTrue();
    PullRequestBuildClassifier.RequiresBuild([ToolsPath]).ShouldBeTrue();

    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-config-classifier-move-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      await CommitFileAsync(root, LegacyPath, SkillsNonBuildJson, "base");
      string baseSha = await HeadAsync(root);
      Directory.CreateDirectory(Path.Combine(root, ".tools", "devcli"));
      CommandOutput moveCommandOutput = await GitAsync(root, "mv", LegacyPath, ToolsPath);
      moveCommandOutput.ExitCode.ShouldBe(0, moveCommandOutput.Stderr);
      await CommitStagedAsync(root, "move config");
      string headSha = await HeadAsync(root);
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, headSha);

      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      pullRequestBuildDecision.ChangedPaths.ShouldBe([LegacyPath, ToolsPath], ignoreOrder: true);
      DevCliConfigLocator.Locate(root).SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  private static DirectoryInfo CreateMarkedRepository(string prefix)
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory(prefix);
    Directory.CreateDirectory(Path.Combine(repoDirectoryInfo.FullName, ".git"));
    return repoDirectoryInfo;
  }

  private static string FullPath(string root, string relativePath) =>
    Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));

  private static void WriteFile(string root, string relativePath, string content)
  {
    string fullPath = FullPath(root, relativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    File.WriteAllText(fullPath, content);
  }

  private static async Task<(string Main, string Worktree)> CreateLinkedWorktreeAsync(string parent)
  {
    string main = Path.Combine(parent, "main");
    string worktree = Path.Combine(parent, "linked");
    await CommitFileAsync(main, "kanban/task.md", "a", "base");
    CommandOutput worktreeCommandOutput = await GitAsync(main, "worktree", "add", "-b", "task", worktree);
    worktreeCommandOutput.ExitCode.ShouldBe(0, worktreeCommandOutput.Stderr);
    return (main, worktree);
  }

  private static async Task<(string BaseSha, string HeadSha)> SkillsChangeHistoryAsync(string root)
  {
    await CommitFileAsync(root, "kanban/task.md", "a", "base");
    string baseSha = await HeadAsync(root);
    await CommitFileAsync(root, "skills/a.cs", "class A {}", "skills");
    return (baseSha, await HeadAsync(root));
  }

  private static async Task<string> WriteEventAsync(string directory, string baseSha, string headSha)
  {
    string path = Path.Combine(directory, "event.json");
    await File.WriteAllTextAsync(
      path,
      "{\"pull_request\":{\"base\":{\"sha\":\"" + baseSha + "\"},\"head\":{\"sha\":\"" + headSha + "\"}}}");
    return path;
  }

  private static async Task CommitFileAsync(string root, string relativePath, string content, string message)
  {
    WriteFile(root, relativePath, content);
    if (!Directory.Exists(Path.Combine(root, ".git")) && !File.Exists(Path.Combine(root, ".git")))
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
