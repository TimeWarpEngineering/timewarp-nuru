#!/usr/bin/env -S dotnet --

#region Purpose
// Only the vendor file configures either reader. Old files have no effect.
#endregion

#region Design
// - Same scratch-repository approach as dev-cli-config-01: locator-only cases mark the root with
//   an empty .git directory; classifier and worktree cases run real git.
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
public class DevCliConfigVendorPathTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevCliConfigVendorPathTests>();

  private const string VendorPath = ".tools/timewarp/dev-cli/dev.jsonc";
  private const string PilotPath = ".tools/devcli/dev.jsonc";
  private const string LegacyPath = ".timewarp/dev.jsonc";

  private const string SkillsNonBuildJson = """{ "pullRequestBuild": { "nonBuildPaths": ["skills/**"] } }""";

  private const string ReadmeBuildJson = """{ "pullRequestBuild": { "buildPaths": ["readme.md"] } }""";

  private const string CheckVersionJson = """{ "checkVersionConfig": { "packages": ["Legacy.Package"] } }""";

  private const string AttestationJson = """{ "attestation": { "mode": "off" } }""";

  public static async Task Vendor_wins_over_pilot_and_legacy_and_nothing_merges()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-all-differ-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, ReadmeBuildJson);
      WriteFile(repoDirectoryInfo.FullName, PilotPath, CheckVersionJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, AttestationJson);

      RepoConfig repoConfig = await RepoConfigService.LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.BuildPaths.ShouldBe(["readme.md"]);
      repoConfig.CheckVersionConfig.ShouldBeNull();
      repoConfig.AttestationConfig.ShouldBeNull();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Malformed_vendor_file_keeps_the_error_and_does_not_fall_back()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-malformed-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, "{ not json");
      WriteFile(repoDirectoryInfo.FullName, PilotPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);

      await Should.ThrowAsync<System.Text.Json.JsonException>(() => RepoConfigService.LoadAsync(repoDirectoryInfo.FullName).AsTask());
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Retired_paths_alone_use_defaults()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-absent-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, PilotPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);
      DevCliConfigLocator.Locate(repoDirectoryInfo.FullName).ShouldBeNull();

      RepoConfig repoConfig = await RepoConfigService.LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldBeNull();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_ignores_retired_paths()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-vendor-classifier-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      await CommitFileAsync(root, "kanban/task.md", "a", "base");
      string baseSha = await HeadAsync(root);
      await CommitFileAsync(root, "skills/a.cs", "class A {}", "skills");
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, await HeadAsync(root));
      string nested = Path.Combine(root, "skills");
      WriteFile(root, PilotPath, SkillsNonBuildJson);
      WriteFile(root, LegacyPath, SkillsNonBuildJson);
      (await PullRequestBuildClassifier.DecideFromRepositoryAsync(nested, "pull_request", eventPath))
        .RequiresBuild.ShouldBeTrue();

      WriteFile(root, VendorPath, SkillsNonBuildJson);
      PullRequestBuildDecision vendorPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(nested, "pull_request", eventPath);
      vendorPullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      vendorPullRequestBuildDecision.Message.ShouldStartWith(PullRequestBuildClassifier.SkipMessage);
      vendorPullRequestBuildDecision.Message.ShouldNotContain("Warning:");

      WriteFile(root, VendorPath, "{ not json");
      PullRequestBuildDecision malformedPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(nested, "pull_request", eventPath);
      malformedPullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      malformedPullRequestBuildDecision.Message.ShouldStartWith($"{VendorPath} could not be read");
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Moving_to_the_vendor_layout_builds()
  {
    PullRequestBuildConfig nuruPullRequestBuildConfig = new()
    {
      BuildPaths = ["readme.md", "assets/logo.png"],
      NonBuildPaths = ["skills/**", ".agent/**", ".claude/**"]
    };
    foreach (string path in new[]
    {
      VendorPath,
      ".tools/timewarp/ganda/audit/line-cap-baseline.json",
      ".tools/timewarp/ganda/audit/suppression-baseline.json"
    })
    {
      PullRequestBuildClassifier.RequiresBuild([path]).ShouldBeTrue(path);
      PullRequestBuildClassifier.RequiresBuild([path], nuruPullRequestBuildConfig).ShouldBeTrue(path);
    }

    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-vendor-move-");
    try
    {
      string root = Path.Combine(parentDirectoryInfo.FullName, "repo");
      await CommitFileAsync(root, PilotPath, SkillsNonBuildJson, "base");
      string baseSha = await HeadAsync(root);
      Directory.CreateDirectory(Path.Combine(root, ".tools", "timewarp", "dev-cli"));
      CommandOutput moveCommandOutput = await GitAsync(root, "mv", PilotPath, VendorPath);
      moveCommandOutput.ExitCode.ShouldBe(0, moveCommandOutput.Stderr);
      await CommitStagedAsync(root, "move config");
      string eventPath = await WriteEventAsync(parentDirectoryInfo.FullName, baseSha, await HeadAsync(root));

      PullRequestBuildDecision pullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(root, "pull_request", eventPath);
      pullRequestBuildDecision.RequiresBuild.ShouldBeTrue();
      pullRequestBuildDecision.ChangedPaths.ShouldBe([PilotPath, VendorPath], ignoreOrder: true);
      DevCliConfigLocator.Locate(root).ShouldBe(FullPath(root, VendorPath));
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
