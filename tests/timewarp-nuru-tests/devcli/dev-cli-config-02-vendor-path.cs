#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the vendor path in DevCliConfigLocator (task 632): .tools/timewarp/dev-cli/dev.jsonc wins
// over the pilot .tools/devcli/dev.jsonc and the legacy .timewarp/dev.jsonc. Covers precedence
// across all three, identical and conflicting copies, a malformed vendor file, absent config,
// checkout isolation in a linked worktree, and the classifier on the vendor path and on the move
// Nuru task 633 makes. The pilot and legacy cases stay in dev-cli-config-01-discovery.cs.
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

  private const string CheckVersionJson = """{ "checkVersion": { "packages": ["Legacy.Package"] } }""";

  private const string AttestationJson = """{ "attestation": { "mode": "off" } }""";

  public static async Task Candidates_are_in_precedence_order()
  {
    DevCliConfigLocator.Candidates.Select(devCliConfigCandidate => devCliConfigCandidate.RelativePath)
      .ShouldBe([VendorPath, PilotPath, LegacyPath]);
    DevCliConfigLocator.Candidates.Select(devCliConfigCandidate => devCliConfigCandidate.DevCliConfigSource)
      .ShouldBe([DevCliConfigSource.Vendor, DevCliConfigSource.Pilot, DevCliConfigSource.Legacy]);
    DevCliConfigLocator.RelativePathOf(DevCliConfigSource.None).ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Vendor_only_is_selected()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-only-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, SkillsNonBuildJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Vendor);
      devCliConfigLocation.RelativePath.ShouldBe(VendorPath);
      devCliConfigLocation.ConfigPath.ShouldBe(FullPath(repoDirectoryInfo.FullName, VendorPath));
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

  public static async Task Vendor_wins_over_pilot_and_legacy_and_nothing_merges()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-all-differ-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, ReadmeBuildJson);
      WriteFile(repoDirectoryInfo.FullName, PilotPath, CheckVersionJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, AttestationJson);

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Vendor);
      devCliConfigLocation.Diagnostic.ShouldNotBeNull();
      devCliConfigLocation.Diagnostic.ShouldContain($"{VendorPath}, {PilotPath} and {LegacyPath} all exist and differ.");
      devCliConfigLocation.Diagnostic.ShouldContain($"Using {VendorPath}; {PilotPath} and {LegacyPath} are ignored and nothing is merged.");

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.BuildPaths.ShouldBe(["readme.md"]);
      repoConfig.CheckVersionConfig.ShouldBeNull();
      repoConfig.AttestationConfig.ShouldBeNull();
      testTerminal.ErrorContains(devCliConfigLocation.Diagnostic).ShouldBeTrue();
      testTerminal.Output.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Identical_copies_on_every_path_are_silent()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-same-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, PilotPath, SkillsNonBuildJson);
      DevCliConfigLocator.Locate(repoDirectoryInfo.FullName).Diagnostic.ShouldBeNull();

      WriteFile(repoDirectoryInfo.FullName, LegacyPath, SkillsNonBuildJson);
      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Vendor);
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

  public static async Task Only_the_differing_copy_is_named()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-one-differs-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, PilotPath, SkillsNonBuildJson);
      WriteFile(repoDirectoryInfo.FullName, LegacyPath, CheckVersionJson);

      string? diagnostic = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName).Diagnostic;
      diagnostic.ShouldNotBeNull();
      diagnostic.ShouldStartWith($"Warning: {VendorPath} and {LegacyPath} both exist and differ.");
      diagnostic.ShouldContain($"{LegacyPath} is ignored and nothing is merged");
      diagnostic.ShouldNotContain(PilotPath);
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Malformed_vendor_file_keeps_the_error_and_does_not_fall_back()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-malformed-");
    try
    {
      WriteFile(repoDirectoryInfo.FullName, VendorPath, "{ not json");
      WriteFile(repoDirectoryInfo.FullName, PilotPath, SkillsNonBuildJson);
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

  public static async Task Absent_uses_defaults()
  {
    DirectoryInfo repoDirectoryInfo = CreateMarkedRepository("devcli-vendor-absent-");
    try
    {
      Directory.CreateDirectory(Path.Combine(repoDirectoryInfo.FullName, ".tools", "timewarp", "dev-cli"));

      DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(repoDirectoryInfo.FullName);
      devCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.None);
      devCliConfigLocation.ConfigPath.ShouldBeNull();

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(repoDirectoryInfo.FullName);
      repoConfig.PullRequestBuildConfig.ShouldBeNull();
      testTerminal.ErrorOutput.ShouldBeEmpty();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Linked_worktree_reads_its_own_vendor_file()
  {
    DirectoryInfo parentDirectoryInfo = Directory.CreateTempSubdirectory("devcli-vendor-worktree-");
    try
    {
      (string main, string worktree) = await CreateLinkedWorktreeAsync(parentDirectoryInfo.FullName);
      WriteFile(main, VendorPath, CheckVersionJson);
      WriteFile(worktree, PilotPath, SkillsNonBuildJson);
      string nested = Path.Combine(worktree, "kanban", "deep");
      Directory.CreateDirectory(nested);

      DevCliConfigLocation pilotDevCliConfigLocation = DevCliConfigLocator.Locate(nested);
      pilotDevCliConfigLocation.RepoRoot.ShouldBe(worktree);
      pilotDevCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Pilot);
      pilotDevCliConfigLocation.Diagnostic.ShouldBeNull();

      WriteFile(worktree, VendorPath, ReadmeBuildJson);
      DevCliConfigLocation vendorDevCliConfigLocation = DevCliConfigLocator.Locate(nested);
      vendorDevCliConfigLocation.SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Vendor);
      vendorDevCliConfigLocation.ConfigPath.ShouldBe(FullPath(worktree, VendorPath));

      using TestTerminal testTerminal = new();
      RepoConfig repoConfig = await new RepoConfigService(testTerminal).LoadAsync(nested);
      repoConfig.PullRequestBuildConfig.ShouldNotBeNull();
      repoConfig.PullRequestBuildConfig.BuildPaths.ShouldBe(["readme.md"]);
      repoConfig.CheckVersionConfig.ShouldBeNull();
    }
    finally
    {
      parentDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Classifier_reads_the_vendor_path_and_reports_a_conflict()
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

      WriteFile(root, VendorPath, SkillsNonBuildJson);
      PullRequestBuildDecision vendorPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(nested, "pull_request", eventPath);
      vendorPullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      vendorPullRequestBuildDecision.Message.ShouldStartWith(PullRequestBuildClassifier.SkipMessage);
      vendorPullRequestBuildDecision.Message.ShouldNotContain("Warning:");

      WriteFile(root, PilotPath, ReadmeBuildJson);
      PullRequestBuildDecision conflictPullRequestBuildDecision =
        await PullRequestBuildClassifier.DecideFromRepositoryAsync(nested, "pull_request", eventPath);
      conflictPullRequestBuildDecision.RequiresBuild.ShouldBeFalse();
      conflictPullRequestBuildDecision.Message.ShouldContain($"{VendorPath} and {PilotPath} both exist and differ");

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
      DevCliConfigLocator.Locate(root).SelectedDevCliConfigSource.ShouldBe(DevCliConfigSource.Vendor);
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
