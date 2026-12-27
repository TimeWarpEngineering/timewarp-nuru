#region Purpose
// Implements the opt-in --check-updates route using the entry assembly's GitHub metadata.
#endregion

namespace TimeWarp.Nuru;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class UpdateChecker
{
  private static readonly Regex GitHubUrlRegex = new(@"^https?://github\.com/([^/]+)/([^/\.]+)(?:\.git)?/?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

  public static async Task CheckForUpdatesAsync(ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    Assembly? entryAssembly = Assembly.GetEntryAssembly();

    if (entryAssembly is null)
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: Cannot determine entry assembly").ConfigureAwait(false);
      return;
    }

    List<AssemblyMetadataAttribute> metadata = [.. entryAssembly.GetCustomAttributes<AssemblyMetadataAttribute>()];
    string? repositoryUrl = metadata.Find(assemblyMetadataAttribute => assemblyMetadataAttribute.Key == "RepositoryUrl")?.Value;

    if (string.IsNullOrEmpty(repositoryUrl))
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: RepositoryUrl not configured in project").ConfigureAwait(false);
      return;
    }

    Match githubMatch = GitHubUrlRegex.Match(repositoryUrl);
    if (!githubMatch.Success)
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: RepositoryUrl is not a GitHub URL").ConfigureAwait(false);
      return;
    }

    string owner = githubMatch.Groups[1].Value;
    string repo = githubMatch.Groups[2].Value;

    string currentVersion = entryAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
      ?? entryAssembly.GetName().Version?.ToString()
      ?? string.Empty;

    if (string.IsNullOrEmpty(currentVersion))
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: Cannot determine current version").ConfigureAwait(false);
      return;
    }

    int plusIndex = currentVersion.IndexOf('+', StringComparison.Ordinal);
    if (plusIndex >= 0)
    {
      currentVersion = currentVersion[..plusIndex];
    }

    bool isPrerelease = currentVersion.Contains('-', StringComparison.Ordinal);

    string appName = entryAssembly.GetName().Name ?? "NuruApp";

    try
    {
      CheckUpdatesGitHubRelease[] releases = await FetchGitHubReleasesAsync(owner, repo, appName).ConfigureAwait(false);

      if (releases.Length == 0)
      {
        await terminal.WriteErrorLineAsync("Unable to check for updates: No releases found").ConfigureAwait(false);
        return;
      }

      CheckUpdatesGitHubRelease[] candidateReleases = isPrerelease
        ? releases
        : [.. releases.Where(checkUpdatesGitHubRelease => !checkUpdatesGitHubRelease.Prerelease)];

      CheckUpdatesGitHubRelease? latestCheckUpdatesGitHubRelease = FindLatestRelease(candidateReleases, currentVersion);

      if (latestCheckUpdatesGitHubRelease is null)
      {
        await terminal.WriteLineAsync("\u2713 You are on the latest version".Green()).ConfigureAwait(false);
        return;
      }

      string latestVersion = NormalizeTagVersion(latestCheckUpdatesGitHubRelease.TagName);
      await terminal.WriteLineAsync($"\u26a0 A newer version is available: {latestVersion}".Yellow()).ConfigureAwait(false);
      if (latestCheckUpdatesGitHubRelease.PublishedAt.HasValue)
      {
        await terminal.WriteLineAsync($"  Released: {latestCheckUpdatesGitHubRelease.PublishedAt.Value:yyyy-MM-dd}").ConfigureAwait(false);
      }

      await terminal.WriteLineAsync($"  {latestCheckUpdatesGitHubRelease.HtmlUrl}").ConfigureAwait(false);
    }
    catch (HttpRequestException httpRequestException)
    {
      await terminal.WriteErrorLineAsync($"Unable to check for updates: Network error - {httpRequestException.Message}").ConfigureAwait(false);
    }
    catch (TaskCanceledException)
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: Request timed out").ConfigureAwait(false);
    }
    catch (JsonException)
    {
      await terminal.WriteErrorLineAsync("Unable to check for updates: Invalid response from GitHub").ConfigureAwait(false);
    }
  }

  private static async Task<CheckUpdatesGitHubRelease[]> FetchGitHubReleasesAsync(string owner, string repo, string userAgent)
  {
    using HttpClient httpClient = new();
    httpClient.DefaultRequestHeaders.Add("User-Agent", userAgent);
    httpClient.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
    httpClient.Timeout = TimeSpan.FromSeconds(10);

    Uri apiUri = new($"https://api.github.com/repos/{owner}/{repo}/releases");
    using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(apiUri).ConfigureAwait(false);
    httpResponseMessage.EnsureSuccessStatusCode();

    string json = await httpResponseMessage.Content.ReadAsStringAsync().ConfigureAwait(false);
    return CheckUpdatesGitHubRelease.ParseReleases(json);
  }

  private static CheckUpdatesGitHubRelease? FindLatestRelease(CheckUpdatesGitHubRelease[] releases, string currentVersion)
  {
    CheckUpdatesGitHubRelease? latestCheckUpdatesGitHubRelease = null;
    string latestVersion = currentVersion;

    foreach (CheckUpdatesGitHubRelease checkUpdatesGitHubRelease in releases)
    {
      string releaseVersion = NormalizeTagVersion(checkUpdatesGitHubRelease.TagName);
      if (CheckUpdatesSemVerComparer.Compare(releaseVersion, latestVersion) > 0)
      {
        latestCheckUpdatesGitHubRelease = checkUpdatesGitHubRelease;
        latestVersion = releaseVersion;
      }
    }

    return latestCheckUpdatesGitHubRelease;
  }

  private static string NormalizeTagVersion(string tagName) =>
    tagName is ['v' or 'V', ..] ? tagName[1..] : tagName;

  private static class CheckUpdatesSemVerComparer
  {
    public static int Compare(string version1, string version2)
    {
      (string baseVersion1, string? prerelease1) = SplitVersion(version1);
      (string baseVersion2, string? prerelease2) = SplitVersion(version2);

      int baseComparison = CompareBaseVersions(baseVersion1, baseVersion2);
      if (baseComparison != 0)
      {
        return baseComparison;
      }

      if (prerelease1 is null && prerelease2 is null)
      {
        return 0;
      }

      if (prerelease1 is null)
      {
        return 1;
      }

      if (prerelease2 is null)
      {
        return -1;
      }

      return ComparePrereleaseLabels(prerelease1, prerelease2);
    }

    private static (string BaseVersion, string? Prerelease) SplitVersion(string version)
    {
      int dashIndex = version.IndexOf('-', StringComparison.Ordinal);
      if (dashIndex >= 0)
      {
        return (version[..dashIndex], version[(dashIndex + 1)..]);
      }

      return (version, null);
    }

    private static int CompareBaseVersions(string baseVersion1, string baseVersion2)
    {
      string[] parts1 = baseVersion1.Split('.');
      string[] parts2 = baseVersion2.Split('.');

      int maxParts = Math.Max(parts1.Length, parts2.Length);
      for (int i = 0; i < maxParts; i++)
      {
        int num1 = i < parts1.Length && int.TryParse(parts1[i], out int n1) ? n1 : 0;
        int num2 = i < parts2.Length && int.TryParse(parts2[i], out int n2) ? n2 : 0;

        if (num1 != num2)
        {
          return num1.CompareTo(num2);
        }
      }

      return 0;
    }

    private static int ComparePrereleaseLabels(string prerelease1, string prerelease2)
    {
      string[] segments1 = prerelease1.Split('.');
      string[] segments2 = prerelease2.Split('.');

      int maxSegments = Math.Max(segments1.Length, segments2.Length);
      for (int i = 0; i < maxSegments; i++)
      {
        if (i >= segments1.Length)
        {
          return -1;
        }

        if (i >= segments2.Length)
        {
          return 1;
        }

        string seg1 = segments1[i];
        string seg2 = segments2[i];

        bool isNum1 = int.TryParse(seg1, out int num1);
        bool isNum2 = int.TryParse(seg2, out int num2);

        if (isNum1 && isNum2)
        {
          int numCompare = num1.CompareTo(num2);
          if (numCompare != 0)
          {
            return numCompare;
          }
        }
        else if (isNum1)
        {
          return -1;
        }
        else if (isNum2)
        {
          return 1;
        }
        else
        {
          int strCompare = StringComparer.Ordinal.Compare(seg1, seg2);
          if (strCompare != 0)
          {
            return strCompare;
          }
        }
      }

      return 0;
    }
  }
}
