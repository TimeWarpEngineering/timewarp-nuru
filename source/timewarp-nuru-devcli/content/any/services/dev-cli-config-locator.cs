#region Purpose
// The one rule for where a repo's dev-cli configuration file lives (kanban tasks 630-002, 632).
// RepoConfigService and PullRequestBuildClassifier both ask it, so the two readers never
// disagree about which dev.jsonc a repo uses.
#endregion
#region Design
// Precedence, first match wins:
//   1. An explicit configuration a caller supplies. The locator is not asked: the two-argument
//      PullRequestBuildClassifier.DecideAsync takes its PullRequestBuildConfig as an argument,
//      and command options (check-version --package, workflow --attestation-mode) still win over
//      the values in the file. No file-path override exists today, so none is added here.
//   2. .tools/timewarp/dev-cli/dev.jsonc, the vendor-scoped location (TimeWarp's namespace in the
//      shared .tools layout; Nuru task 632, timewarp-flow task 270).
//   3. .tools/devcli/dev.jsonc, the pilot location (Nuru 630-002 and 630-003, Flow 265).
//   4. .timewarp/dev.jsonc, the legacy location.
//   5. No file: the readers' existing defaults (an empty RepoConfig, no pullRequestBuild).
//
// Candidates lists the files in that order. The first one present is selected and the others are
// never read for configuration, so values are never combined. Every other present file is
// compared with the selected one byte for byte. Identical copies are the staged migration (an
// older DevCli or Ganda still reads a lower-precedence path) and are not reported. Each copy that
// differs is named in Diagnostic, which also names the selected file and says nothing is merged.
// A copy that cannot be read for that comparison is named the same way, with the error. Reading and
// parsing the selected file stays with each reader, so each keeps its own parse and error behavior:
// a malformed selected file is an error even when a lower-precedence copy would parse.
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
  Vendor,
  Pilot,
  Legacy
}

internal sealed record DevCliConfigCandidate(DevCliConfigSource DevCliConfigSource, string RelativePath);

internal sealed record DevCliConfigLocation(
  string? RepoRoot,
  string? ConfigPath,
  DevCliConfigSource SelectedDevCliConfigSource,
  string? Diagnostic)
{
  public string? RelativePath => DevCliConfigLocator.RelativePathOf(SelectedDevCliConfigSource);
}

internal static class DevCliConfigLocator
{
  public const string VendorConfigRelativePath = ".tools/timewarp/dev-cli/dev.jsonc";
  public const string PilotConfigRelativePath = ".tools/devcli/dev.jsonc";
  public const string LegacyConfigRelativePath = ".timewarp/dev.jsonc";

  public static IReadOnlyList<DevCliConfigCandidate> Candidates { get; } =
  [
    new(DevCliConfigSource.Vendor, VendorConfigRelativePath),
    new(DevCliConfigSource.Pilot, PilotConfigRelativePath),
    new(DevCliConfigSource.Legacy, LegacyConfigRelativePath)
  ];

  public static string? RelativePathOf(DevCliConfigSource devCliConfigSource)
  {
    foreach (DevCliConfigCandidate devCliConfigCandidate in Candidates)
    {
      if (devCliConfigCandidate.DevCliConfigSource == devCliConfigSource)
      {
        return devCliConfigCandidate.RelativePath;
      }
    }

    return null;
  }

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
    List<DevCliConfigCandidate> present = [];
    foreach (DevCliConfigCandidate devCliConfigCandidate in Candidates)
    {
      if (File.Exists(FullPath(repoRoot, devCliConfigCandidate.RelativePath)))
      {
        present.Add(devCliConfigCandidate);
      }
    }

    if (present.Count == 0)
    {
      return new DevCliConfigLocation(repoRoot, null, DevCliConfigSource.None, null);
    }

    DevCliConfigCandidate selectedDevCliConfigCandidate = present[0];
    string selectedPath = FullPath(repoRoot, selectedDevCliConfigCandidate.RelativePath);
    string? diagnostic = present.Count > 1 ? CompareCopies(repoRoot, selectedDevCliConfigCandidate, present.Skip(1)) : null;
    return new DevCliConfigLocation(repoRoot, selectedPath, selectedDevCliConfigCandidate.DevCliConfigSource, diagnostic);
  }

  private static string FullPath(string repoRoot, string relativePath) =>
    Path.Combine(repoRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));

  private static string? CompareCopies(
    string repoRoot,
    DevCliConfigCandidate selectedDevCliConfigCandidate,
    IEnumerable<DevCliConfigCandidate> others)
  {
    List<string> differing = [];
    List<string> uncompared = [];
    List<string> ignored = [];
    byte[]? selectedBytes = null;
    foreach (DevCliConfigCandidate devCliConfigCandidate in others)
    {
      try
      {
        selectedBytes ??= File.ReadAllBytes(FullPath(repoRoot, selectedDevCliConfigCandidate.RelativePath));
        byte[] otherBytes = File.ReadAllBytes(FullPath(repoRoot, devCliConfigCandidate.RelativePath));
        if (selectedBytes.AsSpan().SequenceEqual(otherBytes))
        {
          continue;
        }

        differing.Add(devCliConfigCandidate.RelativePath);
      }
      catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
      {
        uncompared.Add(
          $"{selectedDevCliConfigCandidate.RelativePath} and {devCliConfigCandidate.RelativePath} both exist and could not be compared ({exception.Message}).");
      }

      ignored.Add(devCliConfigCandidate.RelativePath);
    }

    if (ignored.Count == 0)
    {
      return null;
    }

    List<string> sentences = [];
    if (differing.Count > 0)
    {
      string quantifier = differing.Count == 1 ? "both" : "all";
      sentences.Add($"{JoinNames([selectedDevCliConfigCandidate.RelativePath, .. differing])} {quantifier} exist and differ.");
    }

    sentences.AddRange(uncompared);
    string ignoredNames = JoinNames(ignored);
    bool one = ignored.Count == 1;
    sentences.Add(
      $"Using {selectedDevCliConfigCandidate.RelativePath}; {ignoredNames} {(one ? "is" : "are")} ignored and nothing is merged. "
      + $"Make the files identical while older tools still read {ignoredNames}, or delete {(one ? "it" : "them")}.");
    return "Warning: " + string.Join(' ', sentences);
  }

  private static string JoinNames(List<string> names) =>
    names.Count == 1
      ? names[0]
      : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
}
