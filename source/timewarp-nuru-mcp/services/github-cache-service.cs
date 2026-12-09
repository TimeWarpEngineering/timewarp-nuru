#region Purpose
// Fetches content from GitHub with multi-tier caching for the MCP tools.
#endregion

#region Design
// Cache order is memory, then disk, then GitHub; ForceRefresh skips the first two. When the fetch fails
// with an HTTP error, a disk entry is served even if expired. Fetches are limited to
// raw.githubusercontent.com under the repo path, to the allowed path prefixes (samples and
// documentation by default), and reject scheme, traversal and percent-encoded forms; the check is
// repeated on the normalized absolute path so an encoding trick missed by the literal checks is still
// blocked. IsSafeCacheId guards ids used as cache or manifest keys. Disk cache names keep the full
// relative path with separators replaced and keep the extension, so same-named files in different
// directories or differing only by extension do not collide, and a path cannot escape the cache
// directory; a hash is the fallback for pathological names. A disk entry with a .md name is still read
// for compatibility with older caches. MemoryCache is a ConcurrentDictionary because tool calls run
// concurrently.
#endregion

namespace TimeWarp.Nuru.Mcp.Services;

internal static class GitHubCacheService
{
  private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(10) };
  private static readonly ConcurrentDictionary<string, CachedContent> MemoryCache = [];
  private static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromHours(1);

  internal const string GitHubRawBaseUrl = "https://raw.githubusercontent.com/TimeWarpEngineering/timewarp-nuru/master/";
  internal const string AllowedRawHost = "raw.githubusercontent.com";
  internal const string AllowedRepoPathPrefix = "/TimeWarpEngineering/timewarp-nuru/";

  internal static readonly string[] DefaultAllowedPathPrefixes =
  [
    "samples/",
    "documentation/"
  ];

  private static string BaseCacheDirectory => Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
      "TimeWarp.Nuru.Mcp",
      "cache"
  );

  public static async Task<string?> FetchAsync(
      string relativePath,
      string cacheCategory,
      bool forceRefresh = false,
      TimeSpan? cacheTtl = null)
  {
    if (!TryResolveRawContentUri(relativePath, out _, DefaultAllowedPathPrefixes))
    {
      return null;
    }

    TimeSpan ttl = cacheTtl ?? DefaultCacheTtl;
    string cacheKey = $"{cacheCategory}:{relativePath}";
    string cacheDir = Path.Combine(BaseCacheDirectory, cacheCategory);
    string safeName = GetSafeCacheFileName(relativePath);

    if (!forceRefresh && MemoryCache.TryGetValue(cacheKey, out CachedContent? cachedContent) && cachedContent.IsValid(ttl))
    {
      return cachedContent.Content;
    }

    if (!forceRefresh)
    {
      string? diskCached = await ReadFromDiskCacheAsync(cacheDir, safeName, ttl);
      if (diskCached is not null)
      {
        MemoryCache[cacheKey] = new CachedContent(diskCached, DateTime.UtcNow);
        return diskCached;
      }
    }

    try
    {
      string content = await FetchFromGitHubAsync(relativePath);
      MemoryCache[cacheKey] = new CachedContent(content, DateTime.UtcNow);
      await WriteToDiskCacheAsync(cacheDir, safeName, content);
      return content;
    }
    catch (HttpRequestException)
    {
      string? fallback = await ReadFromDiskCacheAsync(cacheDir, safeName, TimeSpan.MaxValue);
      if (fallback is not null)
      {
        return fallback;
      }

      return null;
    }
  }

  internal static bool TryResolveRawContentUri(
      string? relativePath,
      [NotNullWhen(true)] out Uri? uri,
      params string[] allowedPrefixes)
  {
    uri = null;

    if (string.IsNullOrWhiteSpace(relativePath))
    {
      return false;
    }

    string normalized = relativePath.Replace('\\', '/').Trim();

    if (normalized.Contains("://", StringComparison.Ordinal) ||
        normalized.Contains("..", StringComparison.Ordinal) ||
        normalized.Contains('%', StringComparison.Ordinal))
    {
      return false;
    }

    if (Path.IsPathRooted(normalized) ||
        normalized.StartsWith('/', StringComparison.Ordinal) ||
        (normalized.Length >= 2 && char.IsAsciiLetter(normalized[0]) && normalized[1] == ':'))
    {
      return false;
    }

    string? matchedPrefix = null;
    if (allowedPrefixes.Length > 0)
    {
      foreach (string prefix in allowedPrefixes)
      {
        if (normalized.StartsWith(prefix, StringComparison.Ordinal))
        {
          matchedPrefix = prefix;
          break;
        }
      }

      if (matchedPrefix is null)
      {
        return false;
      }
    }

    if (!Uri.TryCreate($"{GitHubRawBaseUrl}{normalized}", UriKind.Absolute, out Uri? resolvedUri))
    {
      return false;
    }

    if (!string.Equals(resolvedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(resolvedUri.Host, AllowedRawHost, StringComparison.OrdinalIgnoreCase) ||
        !resolvedUri.AbsolutePath.StartsWith(AllowedRepoPathPrefix, StringComparison.Ordinal))
    {
      return false;
    }

    if (matchedPrefix is not null)
    {
      string resolvedAllowlistPrefix = $"{AllowedRepoPathPrefix}master/{matchedPrefix}";
      if (!resolvedUri.AbsolutePath.StartsWith(resolvedAllowlistPrefix, StringComparison.Ordinal))
      {
        return false;
      }
    }

    uri = resolvedUri;
    return true;
  }

  internal static bool IsSafeCacheId(string? id)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return false;
    }

    if (id.Contains("..", StringComparison.Ordinal) ||
        id.Contains("://", StringComparison.Ordinal) ||
        id.Contains('/', StringComparison.Ordinal) ||
        id.Contains('\\', StringComparison.Ordinal) ||
        Path.IsPathRooted(id) ||
        (id.Length >= 2 && char.IsAsciiLetter(id[0]) && id[1] == ':'))
    {
      return false;
    }

    return true;
  }

  private static async Task<string> FetchFromGitHubAsync(string relativePath)
  {
    if (!TryResolveRawContentUri(relativePath, out Uri? urlUri, DefaultAllowedPathPrefixes))
    {
      throw new InvalidOperationException($"Refusing to fetch disallowed GitHub path: {relativePath}");
    }

    HttpResponseMessage httpResponseMessage = await HttpClient.GetAsync(urlUri);
    httpResponseMessage.EnsureSuccessStatusCode();
    return await httpResponseMessage.Content.ReadAsStringAsync();
  }

  private static async Task<string?> ReadFromDiskCacheAsync(string cacheDir, string name, TimeSpan ttl)
  {
    try
    {
      string cacheFile = Path.Combine(cacheDir, $"{name}.cache");
      if (!File.Exists(cacheFile))
      {
        cacheFile = Path.Combine(cacheDir, $"{name}.md");
        if (!File.Exists(cacheFile))
          return null;
      }

      string metaFile = Path.Combine(cacheDir, $"{name}.meta");
      if (!File.Exists(metaFile))
        return null;

      string metaContent = await File.ReadAllTextAsync(metaFile);
      if (DateTime.TryParse(metaContent, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime cachedTime))
      {
        if (DateTime.UtcNow - cachedTime.ToUniversalTime() < ttl)
        {
          return await File.ReadAllTextAsync(cacheFile);
        }
      }
    }
    catch (IOException) { }
    catch (UnauthorizedAccessException) { }

    return null;
  }

  private static async Task WriteToDiskCacheAsync(string cacheDir, string name, string content)
  {
    try
    {
      Directory.CreateDirectory(cacheDir);

      string cacheFile = Path.Combine(cacheDir, $"{name}.cache");
      string metaFile = Path.Combine(cacheDir, $"{name}.meta");

      await File.WriteAllTextAsync(cacheFile, content);
      await File.WriteAllTextAsync(metaFile, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }
    catch (IOException) { }
    catch (UnauthorizedAccessException) { }
  }

  internal static string GetSafeCacheFileName(string path)
  {
    string safe = path.Replace('/', '-').Replace('\\', '-');

    if (safe is "." or ".." ||
        safe.Contains("..", StringComparison.Ordinal) ||
        Path.IsPathRooted(safe) ||
        safe.Contains(':', StringComparison.Ordinal))
    {
      byte[] hash = System.Security.Cryptography.SHA256.HashData(
          System.Text.Encoding.UTF8.GetBytes(path));
      return Convert.ToHexString(hash).ToLowerInvariant();
    }

    return safe;
  }

  private sealed class CachedContent
  {
    public string Content { get; }
    public DateTime CachedAt { get; }

    public CachedContent(string content, DateTime cachedAt)
    {
      Content = content;
      CachedAt = cachedAt;
    }

    public bool IsValid(TimeSpan ttl) => DateTime.UtcNow - CachedAt < ttl;
  }
}
