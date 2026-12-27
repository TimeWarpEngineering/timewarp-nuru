#region Purpose
// Define repository-relative exclusions for the green-key tree and workflow paths-ignore.
#endregion

#region Design
// Each excluded directory prefix must end in '/' so it cannot match a sibling with a longer name.
// Use ExcludedFiles for exact paths.
#endregion

namespace DevCli;

internal sealed record GreenKeyPaths(IReadOnlyList<string> ExcludedPrefixes, IReadOnlyList<string> ExcludedFiles)
{
  public IReadOnlyList<string> ExcludedPrefixes { get; } = ValidatePrefixes(ExcludedPrefixes);

  private static System.Collections.ObjectModel.ReadOnlyCollection<string> ValidatePrefixes(IReadOnlyList<string> prefixes)
  {
    string[] snapshot = [.. prefixes];
    foreach (string prefix in snapshot)
    {
      if (string.IsNullOrEmpty(prefix) || !prefix.EndsWith('/'))
      {
        throw new ArgumentException($"Excluded directory prefix '{prefix}' must end in '/'.", nameof(prefixes));
      }
    }

    return Array.AsReadOnly(snapshot);
  }

  internal IEnumerable<string> ExcludedPatterns =>
    ExcludedPrefixes.Select(prefix => prefix + "**").Concat(ExcludedFiles);

  internal bool IsCodeInputPath(string relativePath)
  {
    string? path = Normalize(relativePath);
    if (path is null)
    {
      return false;
    }

    if (IsExcluded(path) || IsExplicitComponent(path))
    {
      return false;
    }

    return true;
  }

  private bool IsExcluded(string path)
  {
    foreach (string file in ExcludedFiles)
    {
      if (string.Equals(path, file, StringComparison.Ordinal))
      {
        return true;
      }
    }

    foreach (string prefix in ExcludedPrefixes)
    {
      if (path.StartsWith(prefix, StringComparison.Ordinal))
      {
        return true;
      }

      string bare = prefix.TrimEnd('/');
      if (string.Equals(path, bare, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static bool IsExplicitComponent(string path) =>
    string.Equals(path, "global.json", StringComparison.Ordinal)
    || string.Equals(path, GreenKeyManifest.WorkflowPath, StringComparison.Ordinal)
    || path.StartsWith(GreenKeyManifest.ScriptsPrefix, StringComparison.Ordinal);

  private static string? Normalize(string relativePath)
  {
    if (string.IsNullOrWhiteSpace(relativePath))
    {
      return null;
    }

    string path = relativePath.Replace('\\', '/').Trim();
    if (path.StartsWith("./", StringComparison.Ordinal))
    {
      path = path[2..];
    }

    return path.Length == 0 ? null : path;
  }
}
