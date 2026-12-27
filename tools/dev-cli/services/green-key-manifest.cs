#region Purpose
// The green-key-v1 manifest: which tracked paths are inputs, the line layout, and its hash.
#endregion

#region Design
// Format id green-key-v1 is the first line. A layout change bumps that id, so old markers cannot hit.
// The manifest is UTF-8, LF, one fact per line, then SHA-256 hex (lowercase). Same line order as
// timewarp-ganda: sdk, global.json, the workflow file, .github/scripts, the runner, container image
// digests, then the code-input tree.
// Code inputs are the committed tree minus paths no nuru job reads. Ganda's exclusions apply
// (kanban/, documentation/, .agent/, skills/). Nuru also skips .claude/, assets/mascot/,
// changelog.md, and assets/timewarp-nuru-avatar.svg: paths-ignore already treats those as non-code,
// and no job packs or lints them. readme.md and assets/logo.png stay inputs because the packages pack them.
// global.json, the workflow file, and .github/scripts are their own lines, not tree lines.
// Explicit components (global.json, the workflow file, scripts) are not code-input tree entries
// but are still hashed on their own lines. Line order is part of the key. Line breaks are dropped
// from values so each value stays on one manifest or log line. A key is a 64-character lowercase
// hex digest.
#endregion

namespace DevCli;

internal static class GreenKeyManifest
{
  internal const string FormatId = "green-key-v1";

  internal const string WorkflowPath = ".github/workflows/workflow.yml";

  internal const string ScriptsPrefix = ".github/scripts/";

  private static readonly string[] ExcludedPrefixes =
  [
    "kanban/",
    "documentation/",
    ".agent/",
    ".claude/",
    "skills/",
    "assets/mascot/"
  ];

  private static readonly string[] ExcludedFiles =
  [
    "changelog.md",
    "assets/timewarp-nuru-avatar.svg"
  ];

  internal static IEnumerable<string> ExcludedPatterns =>
    ExcludedPrefixes.Select(prefix => prefix + "**").Concat(ExcludedFiles);

  internal static bool IsCodeInputPath(string relativePath)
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

  internal static string Build(GreenKeyParts greenKeyParts)
  {
    ArgumentNullException.ThrowIfNull(greenKeyParts);
    StringBuilder stringBuilder = new();
    stringBuilder.Append(FormatId).Append('\n');
    stringBuilder.Append("sdk ").Append(Sdk(greenKeyParts.SdkVersion)).Append('\n');
    stringBuilder.Append("global.json ").Append(greenKeyParts.GlobalJsonBlob ?? "missing").Append('\n');
    stringBuilder.Append("workflow ").Append(WorkflowPath).Append(' ').Append(greenKeyParts.WorkflowBlob ?? "missing").Append('\n');
    foreach (GreenKeyEntry scriptGreenKeyEntry in Sorted(greenKeyParts.Scripts))
    {
      stringBuilder.Append("script ").Append(scriptGreenKeyEntry.Path).Append(' ').Append(scriptGreenKeyEntry.Blob).Append('\n');
    }

    stringBuilder.Append("runner ").Append(OneLine(string.IsNullOrWhiteSpace(greenKeyParts.RunnerImage) ? "unknown" : greenKeyParts.RunnerImage)).Append('\n');
    if (greenKeyParts.ImageLines.Count == 0)
    {
      stringBuilder.Append("images none\n");
    }
    else
    {
      foreach (string image in greenKeyParts.ImageLines.Order(StringComparer.Ordinal))
      {
        stringBuilder.Append("image ").Append(OneLine(image)).Append('\n');
      }
    }

    foreach (GreenKeyEntry greenKeyEntry in Sorted(greenKeyParts.Tree))
    {
      stringBuilder.Append("tree ").Append(greenKeyEntry.Path).Append(' ').Append(greenKeyEntry.Blob).Append('\n');
    }

    return stringBuilder.ToString();
  }

  internal static string Hash(string manifest)
  {
    ArgumentNullException.ThrowIfNull(manifest);
    return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(manifest)));
  }

  internal static bool IsKey(string? key)
  {
    if (key is null || key.Length != 64)
    {
      return false;
    }

    foreach (char character in key)
    {
      bool hex = character is (>= '0' and <= '9') or (>= 'a' and <= 'f') or (>= 'A' and <= 'F');
      if (!hex)
      {
        return false;
      }
    }

    return true;
  }

  internal static string OneLine(string value) =>
    value.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal).Trim();

  private static string Sdk(string? sdkVersion)
  {
    string text = OneLine(sdkVersion ?? "");
    return text.Length == 0 ? "unknown" : text;
  }

  private static bool IsExcluded(string path)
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
    || string.Equals(path, WorkflowPath, StringComparison.Ordinal)
    || path.StartsWith(ScriptsPrefix, StringComparison.Ordinal);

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

  private static List<GreenKeyEntry> Sorted(IReadOnlyList<GreenKeyEntry> entries)
  {
    List<GreenKeyEntry> copy = [.. entries];
    copy.Sort(static (leftGreenKeyEntry, rightGreenKeyEntry) => string.CompareOrdinal(leftGreenKeyEntry.Path, rightGreenKeyEntry.Path));
    return copy;
  }
}

internal readonly record struct GreenKeyEntry(string Path, string Blob);

internal sealed record GreenKeyParts(
  string SdkVersion,
  string? GlobalJsonBlob,
  string? WorkflowBlob,
  IReadOnlyList<GreenKeyEntry> Scripts,
  string RunnerImage,
  IReadOnlyList<string> ImageLines,
  IReadOnlyList<GreenKeyEntry> Tree);
