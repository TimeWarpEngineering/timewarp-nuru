#!/usr/bin/env -S dotnet --

#region Purpose
// Verify default, nested and linked-worktree discovery for both dev.jsonc readers.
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

  private const string VendorPath = ".tools/timewarp/dev-cli/dev.jsonc";

  private const string SkillsNonBuildJson = """
    {
      // skills are not built
      "pullRequestBuild": { "nonBuildPaths": ["skills/**"], },
    }
    """;

  private const string CheckVersionJson = """{ "checkVersionConfig": { "packages": ["Legacy.Package"] } }""";

  public static async Task Absent_uses_defaults()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-config-absent-");
    try
    {
      DevCliConfigLocator.Locate(repoDirectoryInfo.FullName).ShouldBeNull();

      RepoConfig repoConfig = await RepoConfigService.LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldBeNull();
      repoConfig.CheckVersionConfig.ShouldBeNull();
      repoConfig.AttestationConfig.ShouldBeNull();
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
      WriteFile(repoDirectoryInfo.FullName, VendorPath, SkillsNonBuildJson);
      string nested = Path.Combine(repoDirectoryInfo.FullName, "source", "deep", "deeper");
      Directory.CreateDirectory(nested);
      WriteFile(repoDirectoryInfo.FullName, "source/" + VendorPath, CheckVersionJson);

      DevCliConfigLocator.Locate(nested).ShouldBe(FullPath(repoDirectoryInfo.FullName, VendorPath));

      RepoConfig repoConfig = await RepoConfigService.LoadAsync(nested);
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
      WriteFile(main, VendorPath, CheckVersionJson);
      string nested = Path.Combine(worktree, "kanban", "deep");
      Directory.CreateDirectory(nested);

      DevCliConfigLocator.Locate(nested).ShouldBeNull();

      WriteFile(worktree, VendorPath, SkillsNonBuildJson);
      DevCliConfigLocator.Locate(nested).ShouldBe(FullPath(worktree, VendorPath));

      RepoConfig repoConfig = await RepoConfigService.LoadAsync(nested);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.CheckVersionConfig.ShouldBeNull();
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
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
      WriteFile(root, VendorPath, SkillsNonBuildJson);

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
      WriteFile(main, VendorPath, SkillsNonBuildJson);

      (await PullRequestBuildClassifier.DecideFromRepositoryAsync(worktree, "pull_request", eventPath))
        .RequiresBuild.ShouldBeTrue();

      WriteFile(worktree, VendorPath, SkillsNonBuildJson);
      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(Path.Combine(worktree, "skills"), "pull_request", eventPath);
      pullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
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
