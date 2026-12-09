#region Purpose
// Single reader for the release version in source/Directory.Build.props, shared by
// check-version and release so both gates agree on what "the version" is
// (kanban task 470-007, parent-470 finding M10: check-version did not trim the
// <Version> element while release did, so a whitespace-padded element made
// check-version miss an already-published version).
#endregion
#region Design
// Reads {repoRoot}/source/Directory.Build.props, preferring a namespaced
// <Version> (legacy MSBuild namespace) and falling back to an un-namespaced one
// (SDK-style props). The value is trimmed; a missing, empty or whitespace-only
// element yields null so callers hit their existing "could not read Version"
// error instead of comparing "" or "\n  " against NuGet. Parse takes XML already in hand (for
// example from git show) and ignores a leading byte order mark, which git passes through as
// U+FEFF where File.ReadAllText would strip it.
#endregion

namespace DevCli;

internal static class PropsVersionReader
{
  private static readonly System.Xml.Linq.XNamespace MsBuildXNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

  public static string? Read(string? repoRoot)
  {
    if (repoRoot is null)
    {
      return null;
    }

    string sourceDir = Path.Combine(repoRoot, "source");
    if (!Directory.Exists(sourceDir))
    {
      return null;
    }

    string[] buildPropsFiles = Directory.GetFiles(sourceDir, "Directory.Build.props", SearchOption.TopDirectoryOnly);
    if (buildPropsFiles is not { Length: > 0 })
    {
      return null;
    }

    return Parse(File.ReadAllText(buildPropsFiles[0]));
  }

  public static string? Parse(string xml)
  {
    ArgumentNullException.ThrowIfNull(xml);

    System.Xml.Linq.XElement? rootXElement = System.Xml.Linq.XDocument.Parse(xml.TrimStart('\uFEFF')).Root;

    System.Xml.Linq.XElement? versionXElement = rootXElement?.Descendants(MsBuildXNamespace + "Version").FirstOrDefault()
      ?? rootXElement?.Descendants("Version").FirstOrDefault();

    string? version = versionXElement?.Value.Trim();
    return string.IsNullOrEmpty(version) ? null : version;
  }
}
