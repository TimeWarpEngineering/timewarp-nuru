#region Purpose
// Implements the default search query: finds indexed CLI endpoints that match the user's terms and lists
// them.
#endregion

#region Design
// `--cli` takes the app name (WithName / capabilities name) or the executable name; both select the same
// indexed CLI (SearchIndex.ResolveCliNamesAsync). A newer executable refreshes its entry. A miss
// resolves the value on PATH, so it needs the executable name. The CLI is stored under its capabilities
// name with the resolved path, so the same value finds it on the next search without re-indexing.
// The handler writes the human listing itself and returns Unit: a non-Unit return value would be
// serialized by the generated invoker and appended to stdout after the listing. FormatResultHeader:
// Pattern already holds any route-group prefix, and groupPath is metadata, not a command prefix.
#endregion

namespace TimeWarp.Nuru.Search.Endpoints;

[NuruRoute("", Description = "Search indexed CLI endpoints")]
public sealed partial class SearchQuery : SearchGroup, IQuery<Unit>
{
  [Option("--cli", Description = "Filter results to one CLI, by app name or executable name (auto-indexes a PATH executable not yet indexed)")]
  public string? Cli { get; set; }

  [Option("--version", Description = "Show CLI version in results")]
  public bool Version { get; set; }

  [Option("--query", Description = "Search query (positional or named)")]
  public string? Query { get; set; }

  [Option("--group", Description = "Filter results by group path (dotted, e.g. docker.remote) and its children")]
  public string? Group { get; set; }

  [Parameter(Order = 0, Description = "Search query terms", IsCatchAll = true)]
  public string[]? Terms { get; set; }

  [Option("--limit", Description = "Maximum number of results")]
  public int Limit { get; set; } = 50;

  public sealed partial class Handler(
    SearchIndex searchIndex,
    CapabilitiesClient capabilitiesClient,
    ITerminal terminal,
    ILogger<Handler> logger) : IRequestHandler<SearchQuery, Unit>
  {
    public async ValueTask<Unit> Handle(SearchQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);

      string searchQuery = BuildSearchQuery(query);

      if (string.IsNullOrWhiteSpace(searchQuery))
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync("Error: No search query provided. Use --query or pass search terms.").ConfigureAwait(false);
        return default;
      }

      if (!string.IsNullOrEmpty(query.Cli) && !await EnsureCliIndexedAsync(query.Cli, cancellationToken).ConfigureAwait(false))
      {
        return default;
      }

      IReadOnlyList<SearchResult> results = await searchIndex.SearchAsync(
        searchQuery,
        query.Cli,
        query.Group,
        query.Limit,
        cancellationToken).ConfigureAwait(false);

      if (results.Count == 0)
      {
        await terminal.WriteLineAsync("No results found.").ConfigureAwait(false);
        return default;
      }

      await terminal.WriteLineAsync($"Found {results.Count} result(s):").ConfigureAwait(false);
      await terminal.WriteLineAsync().ConfigureAwait(false);

      foreach (SearchResult searchResult in results)
      {
        await terminal.WriteLineAsync(FormatResultHeader(searchResult, query.Version)).ConfigureAwait(false);

        if (!string.IsNullOrEmpty(searchResult.Description))
        {
          await terminal.WriteLineAsync($"    {searchResult.Description}").ConfigureAwait(false);
        }
      }

      return default;
    }

    private async Task<bool> EnsureCliIndexedAsync(string cliName, CancellationToken cancellationToken)
    {
      IReadOnlyList<CliInfo> matches = await searchIndex.ResolveClisAsync(cliName, cancellationToken).ConfigureAwait(false);
      if (matches.Count > 0)
      {
        foreach (CliInfo cliInfo in matches)
        {
          if (cliInfo.CliPath is { } path && File.GetLastWriteTimeUtc(path) > cliInfo.IndexedAt
            && !await AutoIndexAsync(cliInfo.Name, path, cancellationToken).ConfigureAwait(false))
          {
            return false;
          }
        }

        return true;
      }

      string? cliPath = PathResolver.ResolveExecutable(cliName);
      if (cliPath is null)
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync($"Error: CLI '{cliName}' not found in PATH. Cannot auto-index.").ConfigureAwait(false);
        return false;
      }

      return await AutoIndexAsync(cliName, cliPath, cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> AutoIndexAsync(string cliName, string cliPath, CancellationToken cancellationToken)
    {
      LogAutoIndexingCli(logger, cliName, cliPath);

      CliCapabilities? cliCapabilities = await capabilitiesClient.GetCapabilitiesAsync(cliPath, cancellationToken).ConfigureAwait(false);
      if (cliCapabilities is null)
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync($"Error: Failed to get capabilities from '{cliName}'. Cannot auto-index.").ConfigureAwait(false);
        return false;
      }

      await searchIndex.IndexCliAsync(
        cliCapabilities.Name,
        cliCapabilities.Version,
        cliCapabilities.Endpoints,
        cliPath,
        cancellationToken).ConfigureAwait(false);

      await terminal.WriteLineAsync($"Auto-indexed {cliCapabilities.Name} v{cliCapabilities.Version} ({cliCapabilities.Endpoints.Count} endpoints)").ConfigureAwait(false);
      return true;
    }

    internal static string FormatResultHeader(SearchResult searchResult, bool showVersion)
    {
      ArgumentNullException.ThrowIfNull(searchResult);

      string fullPattern = searchResult.Pattern;

      string cliInfo = showVersion
        ? $"{searchResult.CliName}@{searchResult.CliVersion ?? "unknown"}"
        : searchResult.CliName;

      return $"  {fullPattern} [{cliInfo}]";
    }

    private static string BuildSearchQuery(SearchQuery searchQuery)
    {
      if (!string.IsNullOrWhiteSpace(searchQuery.Query))
      {
        return searchQuery.Query;
      }

      if (searchQuery.Terms is { Length: > 0 })
      {
        return string.Join(" ", searchQuery.Terms);
      }

      return string.Empty;
    }

    [LoggerMessage(LogLevel.Information, "Auto-indexing CLI {CliName} from {CliPath}")]
    private static partial void LogAutoIndexingCli(ILogger logger, string cliName, string cliPath);
  }
}
