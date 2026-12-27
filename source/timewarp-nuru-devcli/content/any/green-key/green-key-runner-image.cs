#region Purpose
// The runner and container-image lines of a green-key manifest.
#endregion

#region Design
// Runner image: the hosted ImageOS/ImageVersion, and the
// SHA-256 of /var/lib/dpkg/status when that file exists. The wslc image publishes no image id into
// the job, so the package-status hash is the image version there. A rebuild that changes
// no installed package does not bust the key.
// Container images: docker/podman/nerdctl pull lines and a workflow image: key. Nuru's workflow pulls
// none. An unresolved tag is recorded as tag@unresolved so a tag string change still busts the key.
#endregion

namespace DevCli;

internal static class GreenKeyRunnerImage
{
  private static readonly System.Text.RegularExpressions.Regex ImagePullRegex = new(
    @"^\s*(?:docker|podman|nerdctl)\s+pull\s+(?:--?\S+\s+)*(\S+)",
    System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.Multiline,
    TimeSpan.FromSeconds(1));

  private static readonly System.Text.RegularExpressions.Regex JobImageRegex = new(
    @"^\s*image:\s*['""]?([^\s'""#]+)",
    System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.Multiline,
    TimeSpan.FromSeconds(1));

  internal static string Describe(string? imageOs, string? imageVersion, string? dpkgStatusSha256)
  {
    List<string> parts = [];
    if (!string.IsNullOrWhiteSpace(imageVersion))
    {
      string os = string.IsNullOrWhiteSpace(imageOs) ? "unknown-os" : GreenKeyManifest.OneLine(imageOs);
      parts.Add("hosted-image:" + os + ":" + GreenKeyManifest.OneLine(imageVersion));
    }

    if (!string.IsNullOrWhiteSpace(dpkgStatusSha256))
    {
      parts.Add("dpkg:" + GreenKeyManifest.OneLine(dpkgStatusSha256).ToLowerInvariant());
    }

    return parts.Count == 0 ? "unknown" : string.Join('|', parts);
  }

  internal static IReadOnlyList<string> FindImagePulls(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    HashSet<string> found = [];
    Collect(ImagePullRegex, text, found);
    Collect(JobImageRegex, text, found);
    List<string> tags = [.. found];
    tags.Sort(StringComparer.Ordinal);
    return tags;
  }

  internal static IReadOnlyList<string> ImageLines(IReadOnlyList<string> tags, IReadOnlyDictionary<string, string?> digests)
  {
    ArgumentNullException.ThrowIfNull(tags);
    ArgumentNullException.ThrowIfNull(digests);
    List<string> lines = [];
    foreach (string tag in tags)
    {
      string digest = "unresolved";
      if (digests.TryGetValue(tag, out string? resolved) && !string.IsNullOrWhiteSpace(resolved))
      {
        digest = GreenKeyManifest.OneLine(resolved);
      }

      lines.Add(GreenKeyManifest.OneLine(tag) + "@" + digest);
    }

    lines.Sort(StringComparer.Ordinal);
    return lines;
  }

  private static void Collect(System.Text.RegularExpressions.Regex patternRegex, string text, HashSet<string> found)
  {
    foreach (System.Text.RegularExpressions.Match match in patternRegex.Matches(text))
    {
      if (match.Groups.Count < 2)
      {
        continue;
      }

      string tag = match.Groups[1].Value.Trim().Trim('\'', '"');
      if (tag.Length > 0)
      {
        found.Add(tag);
      }
    }
  }
}
