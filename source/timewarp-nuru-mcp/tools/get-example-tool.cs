#region Purpose
// MCP tool that serves TimeWarp.Nuru code examples from GitHub with caching.
#endregion

#region Design
// MemoryCache is a ConcurrentDictionary because MCP tool calls run concurrently. The example manifest is
// cached for a day and persisted to disk so later processes survive GitHub being unreachable or
// rate-limited; when a fetch fails the last good manifest on disk is used regardless of its age, since
// a stale manifest beats a dead tool. Manifest rows whose id is not a safe cache key, or whose path does
// not resolve under the allowed example prefix, are dropped before they can drive fetch or cache keys.
// Cache read and write errors are ignored: a cache problem must not fail the tool call.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class GetExampleTool
{
  private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(10) };
  private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CachedExample> MemoryCache = [];
  private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(1);
  private static readonly TimeSpan ManifestCacheTtl = TimeSpan.FromHours(24);
  private static readonly string[] ExamplePathPrefixes = ["samples/"];
  private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web)
  {
    TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()
  };

  private static Dictionary<string, ExampleInfo>? DynamicExamples;
  private static DateTime ManifestLastFetched = DateTime.MinValue;

  private static string CacheDirectory => Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
      "TimeWarp.Nuru.Mcp",
      "cache",
      "examples"
  );

  [McpServerTool]
  [Description("Get TimeWarp.Nuru code examples from the repository")]
  public static async Task<string> GetExampleAsync(
      [Description("Example name or 'list' to see all available examples")] string name = "list",
      [Description("Force refresh from GitHub, bypassing cache")] bool forceRefresh = false)
  {
    Dictionary<string, ExampleInfo> examples = await GetExamplesAsync(forceRefresh);

    if (string.Equals(name, "list", StringComparison.OrdinalIgnoreCase))
    {
      return "Available examples:\n" + string.Join("\n", examples.Select(keyValuePair => $"- {keyValuePair.Key}: {keyValuePair.Value.Description}"));
    }

    if (!examples.TryGetValue(name.ToLowerInvariant(), out ExampleInfo? exampleInfo))
    {
      return $"Example '{name}' not found. Available examples: {string.Join(", ", examples.Keys)}";
    }

    if (!forceRefresh && MemoryCache.TryGetValue(name, out CachedExample? cachedExample) && cachedExample.IsValid)
    {
      return cachedExample.Content;
    }

    if (!forceRefresh)
    {
      string? diskCached = await ReadFromDiskCacheAsync(name);
      if (diskCached is not null)
      {
        MemoryCache[name] = new CachedExample(diskCached, DateTime.UtcNow);
        return diskCached;
      }
    }

    try
    {
      string content = await FetchFromGitHubAsync(exampleInfo.Path);
      string result = FormatExample(Path.GetFileName(exampleInfo.Path), exampleInfo.Description, exampleInfo.Path, content);

      MemoryCache[name] = new CachedExample(result, DateTime.UtcNow);
      await WriteToDiskCacheAsync(name, result);

      return result;
    }
    catch (InvalidOperationException invalidOperationException)
    {
      return $"Error getting example: {invalidOperationException.Message}";
    }
    catch (HttpRequestException httpRequestException)
    {
      string? fallback = await ReadFromDiskCacheAsync(name);
      if (fallback is not null)
      {
        return $"{fallback}\n\n// Note: Fetched from cache (GitHub unavailable: {httpRequestException.Message})";
      }

      return $"Error fetching example from GitHub: {httpRequestException.Message}. No cached version available.";
    }
    catch (TaskCanceledException taskCanceledException)
    {
      return $"Error getting example: {taskCanceledException.Message}";
    }
  }

  [McpServerTool]
  [Description("List all available TimeWarp.Nuru examples")]
  public static async Task<string> ListExamplesAsync()
  {
    Dictionary<string, ExampleInfo> examples = await GetExamplesAsync(false);
    return "Available TimeWarp.Nuru examples:\n\n" +
           string.Join("\n", examples.Select(keyValuePair =>
               $"**{keyValuePair.Key}**\n  {keyValuePair.Value.Description}\n  File: {GetGitHubFileUrl(keyValuePair.Value.Path)}\n  Folder: {GetGitHubFolderUrl(keyValuePair.Value.Path)}\n"));
  }

  private static async Task<string> FetchFromGitHubAsync(string path)
  {
    if (!GitHubCacheService.TryResolveRawContentUri(path, out Uri? urlUri, ExamplePathPrefixes))
    {
      throw new InvalidOperationException($"Refusing to fetch disallowed example path: {path}");
    }

    HttpResponseMessage httpResponseMessage = await HttpClient.GetAsync(urlUri);
    httpResponseMessage.EnsureSuccessStatusCode();
    return await httpResponseMessage.Content.ReadAsStringAsync();
  }

  private static async Task<string?> ReadFromDiskCacheAsync(string name)
  {
    try
    {
      string safeName = GitHubCacheService.GetSafeCacheFileName(name);
      string cacheFile = Path.Combine(CacheDirectory, $"{safeName}.cache");
      if (!File.Exists(cacheFile))
        return null;

      string metaFile = Path.Combine(CacheDirectory, $"{safeName}.meta");
      if (!File.Exists(metaFile))
        return null;

      string metaContent = await File.ReadAllTextAsync(metaFile);
      if (DateTime.TryParse(metaContent, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime cachedTime))
      {
        if (DateTime.UtcNow - cachedTime.ToUniversalTime() < CacheTtl)
        {
          return await File.ReadAllTextAsync(cacheFile);
        }
      }
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }

    return null;
  }

  private static async Task WriteToDiskCacheAsync(string name, string content)
  {
    try
    {
      Directory.CreateDirectory(CacheDirectory);

      string safeName = GitHubCacheService.GetSafeCacheFileName(name);
      string cacheFile = Path.Combine(CacheDirectory, $"{safeName}.cache");
      string metaFile = Path.Combine(CacheDirectory, $"{safeName}.meta");

      await File.WriteAllTextAsync(cacheFile, content);
      await File.WriteAllTextAsync(metaFile, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }
  }

  private static string FormatExample(string fileName, string description, string path, string content)
  {
    string fileUrl = GetGitHubFileUrl(path);
    string folderUrl = GetGitHubFolderUrl(path);

    return $"""
            // {fileName}
            // {description}
            //
            // File: {fileUrl}
            // Folder: {folderUrl}

            {content}
            """;
  }

  private static string GetGitHubFileUrl(string path)
  {
    return $"https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/{path}";
  }

  private static string GetGitHubFolderUrl(string path)
  {
    string? directory = Path.GetDirectoryName(path);
    if (string.IsNullOrEmpty(directory))
    {
      return "https://github.com/TimeWarpEngineering/timewarp-nuru/tree/master/samples";
    }

    directory = directory.Replace('\\', '/');
    return $"https://github.com/TimeWarpEngineering/timewarp-nuru/tree/master/{directory}";
  }

  private static async Task<Dictionary<string, ExampleInfo>> GetExamplesAsync(bool forceRefresh)
  {
    if (!forceRefresh &&
        DynamicExamples is not null &&
        DateTime.UtcNow - ManifestLastFetched < ManifestCacheTtl)
    {
      return DynamicExamples;
    }

    string? failureReason;
    try
    {
      Uri manifestUrlUri = new("https://raw.githubusercontent.com/TimeWarpEngineering/timewarp-nuru/master/samples/examples.json");
      HttpResponseMessage httpResponseMessage = await HttpClient.GetAsync(manifestUrlUri);

      if (httpResponseMessage.IsSuccessStatusCode)
      {
        string json = await httpResponseMessage.Content.ReadAsStringAsync();
        Dictionary<string, ExampleInfo>? examples = ParseManifest(json);

        if (examples is not null)
        {
          DynamicExamples = examples;
          ManifestLastFetched = DateTime.UtcNow;
          await WriteToDiskCacheAsync("manifest", json);
          return DynamicExamples;
        }

        failureReason = "Examples manifest was empty or invalid";
      }
      else
      {
        failureReason = $"GitHub returned {(int)httpResponseMessage.StatusCode} ({httpResponseMessage.StatusCode})";
      }
    }
    catch (HttpRequestException httpRequestException)
    {
      failureReason = $"Network error: {httpRequestException.Message}";
    }
    catch (TaskCanceledException taskCanceledException)
    {
      failureReason = $"Request timed out: {taskCanceledException.Message}";
    }
    catch (JsonException jsonException)
    {
      failureReason = $"Failed to parse manifest JSON: {jsonException.Message}";
    }

    Dictionary<string, ExampleInfo>? cached = await TryLoadManifestFromDiskAsync();
    if (cached is not null)
    {
      DynamicExamples = cached;
      ManifestLastFetched = DateTime.UtcNow;
      return cached;
    }

    throw new InvalidOperationException($"Failed to fetch examples manifest from GitHub ({failureReason}) and no cached manifest is available");
  }

  private static Dictionary<string, ExampleInfo>? ParseManifest(string json)
  {
    ExampleManifest? exampleManifest = JsonSerializer.Deserialize<ExampleManifest>(json, JsonSerializerOptions);
    if (exampleManifest?.Examples is null)
      return null;

    Dictionary<string, ExampleInfo> examples = [];
    foreach (ExampleEntry exampleEntry in exampleManifest.Examples)
    {
      if (!GitHubCacheService.IsSafeCacheId(exampleEntry.Id))
        continue;

      if (!GitHubCacheService.TryResolveRawContentUri(exampleEntry.Path, out _, ExamplePathPrefixes))
        continue;

      examples[exampleEntry.Id] = new ExampleInfo(exampleEntry.Path, exampleEntry.Description);
    }

    return examples.Count > 0 ? examples : null;
  }

  private static async Task<Dictionary<string, ExampleInfo>?> TryLoadManifestFromDiskAsync()
  {
    try
    {
      string safeName = GitHubCacheService.GetSafeCacheFileName("manifest");
      string cacheFile = Path.Combine(CacheDirectory, $"{safeName}.cache");
      if (!File.Exists(cacheFile))
        return null;

      string json = await File.ReadAllTextAsync(cacheFile);
      return ParseManifest(json);
    }
    catch (IOException)
    {
      return null;
    }
    catch (UnauthorizedAccessException)
    {
      return null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private sealed record ExampleInfo(string Path, string Description);

  private sealed class ExampleManifest
  {
    public string? Version { get; set; }
    public string? Description { get; set; }
    public List<ExampleEntry>? Examples { get; set; }
  }

  private sealed class ExampleEntry
  {
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Path { get; set; } = "";
    public List<string>? Tags { get; set; }
    public string? Difficulty { get; set; }
  }

  private sealed class CachedExample
  {
    public string Content { get; }
    public DateTime CachedAt { get; }
    public bool IsValid => DateTime.UtcNow - CachedAt < CacheTtl;

    public CachedExample(string content, DateTime cachedAt)
    {
      Content = content;
      CachedAt = cachedAt;
    }
  }
}
