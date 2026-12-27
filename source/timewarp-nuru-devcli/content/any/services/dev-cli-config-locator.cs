#region Purpose
// Resolve the one dev.jsonc shared by the config service, PR classifier and doctor.
#endregion
#region Design
// Git.FindRoot accepts a .git file as well as a directory, so a nested invocation
// in a linked worktree reads that worktree's config. Readers own their error handling.
#endregion

namespace DevCli;

internal static class DevCliConfigLocator
{
  public const string VendorConfigRelativePath = ".tools/timewarp/dev-cli/dev.jsonc";

  public static string? FindRepoRoot(string? startPath = null) =>
    Git.FindRoot(string.IsNullOrWhiteSpace(startPath) ? null : Path.GetFullPath(startPath));

  public static string? Locate(string? startPath = null) =>
    FindRepoRoot(startPath) is string repoRoot ? LocateInRoot(repoRoot) : null;

  public static string? LocateInRoot(string repoRoot)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    string path = Path.Combine(repoRoot, VendorConfigRelativePath.Replace('/', Path.DirectorySeparatorChar));
    return File.Exists(path) ? path : null;
  }
}
