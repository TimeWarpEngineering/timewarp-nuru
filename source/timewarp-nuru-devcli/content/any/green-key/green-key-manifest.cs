#region Purpose
// The green-key-v1 manifest: which tracked paths are inputs, the line layout, and its hash.
#endregion

#region Design
// Format id green-key-v1 is the first line. A layout change bumps that id, so old markers cannot hit.
// The manifest is UTF-8, LF, one fact per line, then SHA-256 hex (lowercase). Same line order as
// timewarp-ganda: sdk, global.json, the workflow file, .github/scripts, the runner, container image
// digests, then the code-input tree.
// The consumer supplies paths that its CI jobs do not read.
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

  internal static string Build(GreenKeyParts greenKeyParts)
  {
    ArgumentNullException.ThrowIfNull(greenKeyParts);
    System.Text.StringBuilder stringBuilder = new();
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
    return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(manifest)));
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
