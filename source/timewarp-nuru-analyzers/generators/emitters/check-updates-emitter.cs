#region Purpose
// Emits the --check-updates handler that AddCheckUpdatesRoute() opts into: CheckForUpdatesAsync
// and its helpers (GitHub URL parsing, release fetch, latest-release pick, SemVer comparison).
#endregion

#region Design
// The emitted code compiles in the consumer's assembly, so it may name only public TimeWarp.Nuru
// surface. JSON deserialization goes through the public CheckUpdatesGitHubRelease.ParseReleases;
// the source-generated JSON context stays internal to the library (naming it here fails with CS0122 in the
// consumer). Repo tests get InternalsVisibleTo, so generator-65 guards this with a consumer
// compilation that has no grant. Regex is constructed at runtime because [GeneratedRegex] cannot
// run on another generator's output.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CheckUpdatesEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel)
  {
    EmitGitHubUrlRegex(stringBuilder);
    stringBuilder.AppendLine();
    EmitCheckForUpdatesMethod(stringBuilder);
    stringBuilder.AppendLine();
    EmitFetchGitHubReleasesMethod(stringBuilder);
    stringBuilder.AppendLine();
    EmitFindLatestRelease(stringBuilder);
    stringBuilder.AppendLine();
    EmitNormalizeTagVersion(stringBuilder);
    stringBuilder.AppendLine();
    EmitSemVerComparer(stringBuilder);
  }

  private static void EmitGitHubUrlRegex(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // CHECK-UPDATES SUPPORT");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static readonly global::System.Text.RegularExpressions.Regex GitHubUrlPattern = new(@\"^https?://github\\.com/([^/]+)/([^/\\.]+)(?:\\.git)?/?$\", global::System.Text.RegularExpressions.RegexOptions.IgnoreCase | global::System.Text.RegularExpressions.RegexOptions.Compiled);");
  }

  private static void EmitCheckForUpdatesMethod(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.Task CheckForUpdatesAsync(ITerminal terminal)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    global::System.Reflection.Assembly? entryAssembly = global::System.Reflection.Assembly.GetEntryAssembly();");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (entryAssembly is null)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: Cannot determine entry assembly\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Get repository URL from assembly metadata");
    stringBuilder.AppendLine("    global::System.Collections.Generic.List<global::System.Reflection.AssemblyMetadataAttribute> metadata = [.. entryAssembly.GetCustomAttributes<global::System.Reflection.AssemblyMetadataAttribute>()];");
    stringBuilder.AppendLine("    string? repositoryUrl = metadata.Find(m => m.Key == \"RepositoryUrl\")?.Value;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (string.IsNullOrEmpty(repositoryUrl))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: RepositoryUrl not configured in project\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Parse GitHub owner and repo from URL");
    stringBuilder.AppendLine("    global::System.Text.RegularExpressions.Match match = GitHubUrlPattern.Match(repositoryUrl);");
    stringBuilder.AppendLine("    if (!match.Success)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: RepositoryUrl is not a GitHub URL\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    string owner = match.Groups[1].Value;");
    stringBuilder.AppendLine("    string repo = match.Groups[2].Value;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Get current version");
    stringBuilder.AppendLine("    string currentVersion = entryAssembly.GetCustomAttribute<global::System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion");
    stringBuilder.AppendLine("      ?? entryAssembly.GetName().Version?.ToString()");
    stringBuilder.AppendLine("      ?? string.Empty;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (string.IsNullOrEmpty(currentVersion))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: Cannot determine current version\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Strip build metadata (+hash) from current version");
    stringBuilder.AppendLine("    int plusIndex = currentVersion.IndexOf('+', global::System.StringComparison.Ordinal);");
    stringBuilder.AppendLine("    if (plusIndex >= 0)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      currentVersion = currentVersion[..plusIndex];");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Determine if current version is pre-release (contains -)");
    stringBuilder.AppendLine("    bool isPrerelease = currentVersion.Contains('-', global::System.StringComparison.Ordinal);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Get app name for User-Agent header");
    stringBuilder.AppendLine("    string appName = entryAssembly.GetName().Name ?? \"NuruApp\";");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    try");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      global::TimeWarp.Nuru.CheckUpdatesGitHubRelease[] releases = await FetchGitHubReleasesAsync(owner, repo, appName).ConfigureAwait(false);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (releases.Length == 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await terminal.WriteErrorLineAsync(\"Unable to check for updates: No releases found\").ConfigureAwait(false);");
    stringBuilder.AppendLine("        return;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      // Filter releases based on pre-release status");
    stringBuilder.AppendLine("      // If current is stable, only consider stable releases");
    stringBuilder.AppendLine("      // If current is pre-release, consider all releases");
    stringBuilder.AppendLine("      global::TimeWarp.Nuru.CheckUpdatesGitHubRelease[] candidateReleases = isPrerelease");
    stringBuilder.AppendLine("        ? releases");
    stringBuilder.AppendLine("        : [.. releases.Where(r => !r.Prerelease)];");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (candidateReleases.Length == 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        terminal.WriteLine(\"\\u2713 You are on the latest version\".Green());");
    stringBuilder.AppendLine("        return;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      // Find the latest release by comparing versions");
    stringBuilder.AppendLine("      global::TimeWarp.Nuru.CheckUpdatesGitHubRelease? latestRelease = FindLatestRelease(candidateReleases, currentVersion);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (latestRelease is null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        terminal.WriteLine(\"\\u2713 You are on the latest version\".Green());");
    stringBuilder.AppendLine("        return;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      // Compare versions");
    stringBuilder.AppendLine("      string latestVersion = NormalizeTagVersion(latestRelease.TagName);");
    stringBuilder.AppendLine("      int comparison = CheckUpdatesSemVerComparer.Compare(currentVersion, latestVersion);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (comparison >= 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        terminal.WriteLine(\"\\u2713 You are on the latest version\".Green());");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("      else");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        terminal.WriteLine($\"\\u26a0 A newer version is available: {latestVersion}\".Yellow());");
    stringBuilder.AppendLine("        if (latestRelease.PublishedAt.HasValue)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          terminal.WriteLine($\"  Released: {latestRelease.PublishedAt.Value:yyyy-MM-dd}\");");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("        terminal.WriteLine($\"  {latestRelease.HtmlUrl}\");");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    catch (global::System.Net.Http.HttpRequestException ex)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync($\"Unable to check for updates: Network error - {ex.Message}\").ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    catch (global::System.Threading.Tasks.TaskCanceledException)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: Request timed out\").ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    catch (global::System.Text.Json.JsonException)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Unable to check for updates: Invalid response from GitHub\").ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
  }

  private static void EmitFetchGitHubReleasesMethod(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.Task<global::TimeWarp.Nuru.CheckUpdatesGitHubRelease[]> FetchGitHubReleasesAsync(string owner, string repo, string userAgent)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    using global::System.Net.Http.HttpClient client = new();");
    stringBuilder.AppendLine("    client.DefaultRequestHeaders.Add(\"User-Agent\", userAgent);");
    stringBuilder.AppendLine("    client.DefaultRequestHeaders.Add(\"Accept\", \"application/vnd.github+json\");");
    stringBuilder.AppendLine("    client.Timeout = global::System.TimeSpan.FromSeconds(10);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    global::System.Uri apiUri = new($\"https://api.github.com/repos/{owner}/{repo}/releases\");");
    stringBuilder.AppendLine("    using global::System.Net.Http.HttpResponseMessage response = await client.GetAsync(apiUri).ConfigureAwait(false);");
    stringBuilder.AppendLine("    response.EnsureSuccessStatusCode();");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);");
    stringBuilder.AppendLine("    return global::TimeWarp.Nuru.CheckUpdatesGitHubRelease.ParseReleases(json);");
    stringBuilder.AppendLine("  }");
  }

  private static void EmitFindLatestRelease(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  private static global::TimeWarp.Nuru.CheckUpdatesGitHubRelease? FindLatestRelease(global::TimeWarp.Nuru.CheckUpdatesGitHubRelease[] releases, string currentVersion)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.CheckUpdatesGitHubRelease? latest = null;");
    stringBuilder.AppendLine("    string latestVersion = currentVersion;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    foreach (global::TimeWarp.Nuru.CheckUpdatesGitHubRelease release in releases)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string releaseVersion = NormalizeTagVersion(release.TagName);");
    stringBuilder.AppendLine("      if (CheckUpdatesSemVerComparer.Compare(releaseVersion, latestVersion) > 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        latest = release;");
    stringBuilder.AppendLine("        latestVersion = releaseVersion;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    return latest;");
    stringBuilder.AppendLine("  }");
  }

  private static void EmitNormalizeTagVersion(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  private static string NormalizeTagVersion(string tagName)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (tagName.StartsWith('v') || tagName.StartsWith('V'))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      return tagName[1..];");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    return tagName;");
    stringBuilder.AppendLine("  }");
  }

  private static void EmitSemVerComparer(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("  private static class CheckUpdatesSemVerComparer");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    public static int Compare(string version1, string version2)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      (string baseVersion1, string? prerelease1) = SplitVersion(version1);");
    stringBuilder.AppendLine("      (string baseVersion2, string? prerelease2) = SplitVersion(version2);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      int baseComparison = CompareBaseVersions(baseVersion1, baseVersion2);");
    stringBuilder.AppendLine("      if (baseComparison != 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        return baseComparison;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (prerelease1 is null && prerelease2 is null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        return 0;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (prerelease1 is null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        return 1;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (prerelease2 is null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        return -1;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return ComparePrereleaseLabels(prerelease1, prerelease2);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    private static (string BaseVersion, string? Prerelease) SplitVersion(string version)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      int dashIndex = version.IndexOf('-', global::System.StringComparison.Ordinal);");
    stringBuilder.AppendLine("      if (dashIndex >= 0)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        return (version[..dashIndex], version[(dashIndex + 1)..]);");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("      return (version, null);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    private static int CompareBaseVersions(string baseVersion1, string baseVersion2)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string[] parts1 = baseVersion1.Split('.');");
    stringBuilder.AppendLine("      string[] parts2 = baseVersion2.Split('.');");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      int maxParts = global::System.Math.Max(parts1.Length, parts2.Length);");
    stringBuilder.AppendLine("      for (int i = 0; i < maxParts; i++)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        int num1 = i < parts1.Length && int.TryParse(parts1[i], out int n1) ? n1 : 0;");
    stringBuilder.AppendLine("        int num2 = i < parts2.Length && int.TryParse(parts2[i], out int n2) ? n2 : 0;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        if (num1 != num2)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          return num1.CompareTo(num2);");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    private static int ComparePrereleaseLabels(string prerelease1, string prerelease2)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string[] segments1 = prerelease1.Split('.');");
    stringBuilder.AppendLine("      string[] segments2 = prerelease2.Split('.');");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      int maxSegments = global::System.Math.Max(segments1.Length, segments2.Length);");
    stringBuilder.AppendLine("      for (int i = 0; i < maxSegments; i++)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        if (i >= segments1.Length)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          return -1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        if (i >= segments2.Length)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        string seg1 = segments1[i];");
    stringBuilder.AppendLine("        string seg2 = segments2[i];");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        bool isNum1 = int.TryParse(seg1, out int num1);");
    stringBuilder.AppendLine("        bool isNum2 = int.TryParse(seg2, out int num2);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        if (isNum1 && isNum2)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          int numCompare = num1.CompareTo(num2);");
    stringBuilder.AppendLine("          if (numCompare != 0)");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            return numCompare;");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("        else if (isNum1)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          return -1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("        else if (isNum2)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("        else");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          int strCompare = global::System.StringComparer.Ordinal.Compare(seg1, seg2);");
    stringBuilder.AppendLine("          if (strCompare != 0)");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            return strCompare;");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
  }
}
