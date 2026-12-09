#region Purpose
// SemVer comparison helpers of NuGetVersionService (CompareVersions, IsVersionPublished and parsing).
#endregion
#region Design
// Follows SemVer 2.0 precedence with NuGet normalization. Build metadata is stripped before
// comparing. A version without a pre-release ranks above the same core with one. Core parts
// compare numerically and a missing or unparsable part counts as 0, so 1.0 equals 1.0.0 equals
// 1.0.0.0. Pre-release identifiers compare left to right: numeric identifiers numerically,
// alphanumeric ones case-insensitively, a numeric identifier below an alphanumeric one, and the
// longer identifier list wins when the shorter is a prefix.
//
// CompareNumericIdentifiers does not parse: it trims leading zeros, then compares by length and
// ordinal digits. Date-stamped identifiers such as ci.20260707191500 overflow Int32, and the
// gate iterates every published version, so one odd feed entry must not crash it. IsNumeric
// treats an empty identifier, as in a malformed "1.0.0-", as non-numeric rather than throwing.
//
// IsVersionPublished tests every published entry for precedence equality, not only the last
// one, so a non-latest duplicate is caught; it replaces a versions[^1]-only membership check.
#endregion

namespace DevCli;

internal sealed partial class NuGetVersionService
{
  public static int CompareVersions(string version1, string version2)
  {
    ArgumentNullException.ThrowIfNull(version1);
    ArgumentNullException.ThrowIfNull(version2);

    string core1 = GetCoreVersion(version1);
    string pre1 = GetPreRelease(version1);
    string core2 = GetCoreVersion(version2);
    string pre2 = GetPreRelease(version2);

    int coreCmp = CompareCoreVersions(core1, core2);
    if (coreCmp != 0)
    {
      return coreCmp;
    }

    bool hasPre1 = pre1.Length > 0;
    bool hasPre2 = pre2.Length > 0;
    if (!hasPre1 && !hasPre2)
    {
      return 0;
    }

    if (!hasPre1)
    {
      return 1;
    }

    if (!hasPre2)
    {
      return -1;
    }

    return ComparePreRelease(pre1, pre2);
  }

  public static bool IsVersionPublished(string sourceVersion, IEnumerable<string> publishedVersions)
  {
    ArgumentNullException.ThrowIfNull(sourceVersion);
    ArgumentNullException.ThrowIfNull(publishedVersions);

    foreach (string published in publishedVersions)
    {
      if (CompareVersions(sourceVersion, published) == 0)
      {
        return true;
      }
    }

    return false;
  }

  private static string GetCoreVersion(string version)
  {
    int plus = version.IndexOf('+');
    string noBuild = plus >= 0 ? version[..plus] : version;
    int dash = noBuild.IndexOf('-');
    return dash >= 0 ? noBuild[..dash] : noBuild;
  }

  private static string GetPreRelease(string version)
  {
    int plus = version.IndexOf('+');
    string noBuild = plus >= 0 ? version[..plus] : version;
    int dash = noBuild.IndexOf('-');
    return dash >= 0 ? noBuild[(dash + 1)..] : "";
  }

  private static int CompareCoreVersions(string core1, string core2)
  {
    string[] parts1 = core1.Split('.');
    string[] parts2 = core2.Split('.');
    int maxLen = Math.Max(parts1.Length, parts2.Length);

    for (int i = 0; i < maxLen; i++)
    {
      int v1 = i < parts1.Length && int.TryParse(parts1[i], out int p1) ? p1 : 0;
      int v2 = i < parts2.Length && int.TryParse(parts2[i], out int p2) ? p2 : 0;

      int cmp = v1.CompareTo(v2);
      if (cmp != 0)
      {
        return cmp;
      }
    }

    return 0;
  }

  private static int ComparePreRelease(string pre1, string pre2)
  {
    string[] ids1 = pre1.Split('.');
    string[] ids2 = pre2.Split('.');
    int maxLen = Math.Max(ids1.Length, ids2.Length);

    for (int i = 0; i < maxLen; i++)
    {
      if (i >= ids1.Length)
      {
        return -1;
      }

      if (i >= ids2.Length)
      {
        return 1;
      }

      string id1 = ids1[i];
      string id2 = ids2[i];
      bool isNum1 = IsNumeric(id1);
      bool isNum2 = IsNumeric(id2);

      int cmp;
      if (isNum1 && isNum2)
      {
        cmp = CompareNumericIdentifiers(id1, id2);
      }
      else if (!isNum1 && !isNum2)
      {
        cmp = string.Compare(id1, id2, StringComparison.OrdinalIgnoreCase);
      }
      else
      {
        cmp = isNum1 ? -1 : 1;
      }

      if (cmp != 0)
      {
        return cmp;
      }
    }

    return 0;
  }

  private static int CompareNumericIdentifiers(string id1, string id2)
  {
    string trimmed1 = id1.TrimStart('0');
    string trimmed2 = id2.TrimStart('0');

    if (trimmed1.Length != trimmed2.Length)
    {
      return trimmed1.Length.CompareTo(trimmed2.Length);
    }

    return string.CompareOrdinal(trimmed1, trimmed2);
  }

  private static bool IsNumeric(string identifier)
  {
    foreach (char c in identifier)
    {
      if (!char.IsDigit(c))
      {
        return false;
      }
    }

    return identifier.Length > 0;
  }
}
