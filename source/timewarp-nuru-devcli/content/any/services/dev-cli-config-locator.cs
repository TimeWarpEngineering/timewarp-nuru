#region Purpose
// The one rule for where a repo's dev-cli configuration file lives (kanban task 630-002).
// RepoConfigService and PullRequestBuildClassifier both ask it, so the two readers never
// disagree about which dev.jsonc a repo uses.
#endregion
#region Design
// Precedence, first match wins:
//   1. An explicit configuration a caller supplies. The locator is not asked: the two-argument
//      PullRequestBuildClassifier.DecideAsync takes its PullRequestBuildConfig as an argument,
//      and command options (check-version --package, workflow --attestation-mode) still win over
//      the values in the file. No file-path override exists today, so none is added here.
//   2. .tools/devcli/dev.jsonc, the tool-owned location from the shared .tools layout
//      (timewarp-flow task 265).
//   3. .timewarp/dev.jsonc, the legacy location.
//   4. No file: the readers' existing defaults (an empty RepoConfig, no pullRequestBuild).
//
// Both files present: the tool-owned file is selected and the legacy file is not read for
// configuration, so values are never combined. When their bytes differ, Diagnostic names both
// paths and says which one is used; identical copies are the staged migration (an older DevCli
// or Ganda still reads the legacy copy) and are not reported. A legacy file that cannot be read
// for that comparison is reported the same way. Reading and parsing the selected file stays with
// each reader, so each keeps its own parse and error behavior.
//
// The repo root comes from Git.FindRoot (TimeWarp.Amuru), which walks up from the start path and
// accepts a .git directory or a .git file. A linked worktree (.git is a file pointing at the main
// repository's worktrees/ entry) therefore resolves to the worktree itself, and a nested
// invocation directory resolves to the root above it. Configuration is never read from the main
// worktree of a linked worktree.
#endregion

namespace DevCli;

internal enum DevCliConfigSource
{
  None,
  Tools,
  Legacy
}

internal sealed record DevCliConfigLocation(
  string? RepoRoot,
  string? ConfigPath,
  DevCliConfigSource SelectedDevCliConfigSource,
  string? Diagnostic)
{
  public string? RelativePath => SelectedDevCliConfigSource switch
  {
    DevCliConfigSource.Tools => DevCliConfigLocator.ToolsConfigRelativePath,
    DevCliConfigSource.Legacy => DevCliConfigLocator.LegacyConfigRelativePath,
    _ => null
  };
}

internal static class DevCliConfigLocator
{
  public const string ToolsConfigRelativePath = ".tools/devcli/dev.jsonc";
  public const string LegacyConfigRelativePath = ".timewarp/dev.jsonc";

  public static string? FindRepoRoot(string? startPath = null) =>
    Git.FindRoot(string.IsNullOrWhiteSpace(startPath) ? null : Path.GetFullPath(startPath));

  public static DevCliConfigLocation Locate(string? startPath = null)
  {
    string? repoRoot = FindRepoRoot(startPath);
    return repoRoot is null
      ? new DevCliConfigLocation(null, null, DevCliConfigSource.None, null)
      : LocateInRoot(repoRoot);
  }

  public static DevCliConfigLocation LocateInRoot(string repoRoot)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    string toolsPath = Path.Combine(repoRoot, ".tools", "devcli", "dev.jsonc");
    string legacyPath = Path.Combine(repoRoot, ".timewarp", "dev.jsonc");
    bool toolsExists = File.Exists(toolsPath);
    bool legacyExists = File.Exists(legacyPath);

    if (toolsExists)
    {
      string? diagnostic = legacyExists ? CompareCopies(toolsPath, legacyPath) : null;
      return new DevCliConfigLocation(repoRoot, toolsPath, DevCliConfigSource.Tools, diagnostic);
    }

    return legacyExists
      ? new DevCliConfigLocation(repoRoot, legacyPath, DevCliConfigSource.Legacy, null)
      : new DevCliConfigLocation(repoRoot, null, DevCliConfigSource.None, null);
  }

  private static string? CompareCopies(string toolsPath, string legacyPath)
  {
    try
    {
      if (File.ReadAllBytes(toolsPath).AsSpan().SequenceEqual(File.ReadAllBytes(legacyPath)))
      {
        return null;
      }

      return $"Warning: {ToolsConfigRelativePath} and {LegacyConfigRelativePath} both exist and differ. "
        + $"Using {ToolsConfigRelativePath}; {LegacyConfigRelativePath} is ignored and nothing is merged. "
        + $"Make the files identical while older tools still read {LegacyConfigRelativePath}, or delete it.";
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return $"Warning: {ToolsConfigRelativePath} and {LegacyConfigRelativePath} both exist and could not be compared "
        + $"({exception.Message}). Using {ToolsConfigRelativePath}; {LegacyConfigRelativePath} is ignored.";
    }
  }
}
