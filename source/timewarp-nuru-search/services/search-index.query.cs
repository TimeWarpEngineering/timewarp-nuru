#region Purpose
// Query side of SearchIndex: SearchAsync, the `--cli` key resolver, FTS query sanitizing and group filter
// helpers.
#endregion

#region Design
// The `--cli` key. Rows are stored under the capabilities name (the app's WithName, or its assembly
// name), and clis.cli_path holds the executable that was run. A user types either: the app name they
// see in results, or the executable name they run (search auto-index resolves that name on PATH). So
// ResolveCliNamesAsync accepts both. An exact capabilities name wins. Otherwise every row whose
// executable file name matches is used, with or without its extension, case-insensitive on Windows
// only. Unlike an exact name, an executable name can select several indexed CLIs.
//
// SanitizeFtsQuery turns free-form input into a valid FTS5 MATCH expression: each whitespace-separated
// token becomes a quoted prefix term, with internal quotes doubled and the star outside the closing
// quote. Control characters are separators, because FTS5 reports an unterminated string for an
// embedded NUL and they carry no search meaning. SearchAsync still catches SqliteException and
// returns no results, so a malformed query degrades and never crashes the CLI. The group filter
// accepts dotted (docker.remote) or space-separated input, normalized to the space-separated form
// stored in group_path, and matches the group or any child on whole segment boundaries only. SQL text
// is built from our own code and user input only goes through parameters.
#endregion

namespace TimeWarp.Nuru.Search.Services;

public sealed partial class SearchIndex
{
  public async Task<IReadOnlyList<SearchResult>> SearchAsync(
    string query,
    string? cliName = null,
    string? groupPath = null,
    int limit = 50,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(query);

    if (!Initialized)
    {
      await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    string sanitizedQuery = SanitizeFtsQuery(query);
    List<SearchResult> results = [];

    if (string.IsNullOrEmpty(sanitizedQuery))
    {
      return results;
    }

    await using SqliteCommand sqliteCommand = SqliteConnection.CreateCommand();

    StringBuilder sqlStringBuilder = new();
    sqlStringBuilder.AppendLine("""
      SELECT e.cli_name, e.pattern, e.description, e.group_path, e.endpoint_json, c.version, endpoints_fts.rank
      FROM endpoints_fts
      JOIN endpoints e ON endpoints_fts.rowid = e.id
      LEFT JOIN clis c ON c.name = e.cli_name
      WHERE endpoints_fts MATCH $query
      """);

    if (!string.IsNullOrEmpty(cliName))
    {
      IReadOnlyList<string> cliNames = await ResolveCliNamesAsync(cliName, cancellationToken).ConfigureAwait(false);

      if (cliNames.Count == 0)
      {
        return results;
      }

      List<string> parameterNames = [];
      for (int i = 0; i < cliNames.Count; i++)
      {
        string parameterName = $"$cliName{i}";
        parameterNames.Add(parameterName);
        sqliteCommand.Parameters.AddWithValue(parameterName, cliNames[i]);
      }

      sqlStringBuilder.Append("  AND e.cli_name IN (").AppendJoin(", ", parameterNames).AppendLine(")");
    }

    string normalizedGroupPath = NormalizeGroupFilter(groupPath);
    if (normalizedGroupPath.Length > 0)
    {
      sqlStringBuilder.AppendLine("  AND (e.group_path LIKE $groupPath ESCAPE '\\' OR e.group_path LIKE $groupPath || ' %' ESCAPE '\\')");
      sqliteCommand.Parameters.AddWithValue("$groupPath", EscapeLikePattern(normalizedGroupPath));
    }

    sqlStringBuilder.AppendLine("  ORDER BY endpoints_fts.rank");
    sqlStringBuilder.AppendLine("  LIMIT $limit");

#pragma warning disable CA2100 // SQL is built from our own code, user input goes through parameters
    sqliteCommand.CommandText = sqlStringBuilder.ToString();
#pragma warning restore CA2100

    sqliteCommand.Parameters.AddWithValue("$query", sanitizedQuery);
    sqliteCommand.Parameters.AddWithValue("$limit", limit);

    try
    {
      await using SqliteDataReader sqliteDataReader = await sqliteCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
      while (await sqliteDataReader.ReadAsync(cancellationToken).ConfigureAwait(false))
      {
        string endpointJson = sqliteDataReader.GetString(4);
        EndpointCapability? endpointCapability = JsonSerializer.Deserialize(endpointJson, SearchIndexJsonContext.Default.EndpointCapability);

        if (endpointCapability is not null)
        {
          results.Add(new SearchResult
          {
            CliName = sqliteDataReader.GetString(0),
            Pattern = sqliteDataReader.GetString(1),
            Description = await sqliteDataReader.IsDBNullAsync(2, cancellationToken).ConfigureAwait(false) ? null : sqliteDataReader.GetString(2),
            GroupPath = sqliteDataReader.GetString(3),
            CliVersion = await sqliteDataReader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : sqliteDataReader.GetString(5),
            EndpointCapability = endpointCapability
          });
        }
      }
    }
    catch (SqliteException sqliteException)
    {
      LogSearchFailed(Logger, sqliteException, query);
      results.Clear();
    }

    return results;
  }

  public async Task<IReadOnlyList<string>> ResolveCliNamesAsync(string cli, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(cli);

    IReadOnlyList<CliInfo> clis = await ListClisAsync(cancellationToken).ConfigureAwait(false);

    if (clis.Any(cliInfo => string.Equals(cliInfo.Name, cli, StringComparison.Ordinal)))
    {
      return [cli];
    }

    return
    [
      .. clis
        .Where(cliInfo => IsExecutableName(cliInfo.CliPath, cli))
        .Select(cliInfo => cliInfo.Name)
    ];
  }

  internal static bool IsExecutableName(string? cliPath, string cli)
  {
    if (string.IsNullOrEmpty(cliPath) || string.IsNullOrEmpty(cli))
    {
      return false;
    }

    StringComparison stringComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    return string.Equals(Path.GetFileName(cliPath), cli, stringComparison)
      || string.Equals(Path.GetFileNameWithoutExtension(cliPath), cli, stringComparison);
  }

  [LoggerMessage(LogLevel.Warning, "Search query could not be executed: {Query}")]
  private static partial void LogSearchFailed(ILogger logger, Exception exception, string query);

  internal static string SanitizeFtsQuery(string query)
  {
    ArgumentNullException.ThrowIfNull(query);

    string[] tokens = StripControlCharacters(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
    List<string> sanitizedTokens = [];

    foreach (string token in tokens)
    {
      string escaped = token.Replace("\"", "\"\"", StringComparison.Ordinal);
      sanitizedTokens.Add($"\"{escaped}\"*");
    }

    return string.Join(" ", sanitizedTokens);
  }

  private static string StripControlCharacters(string query)
  {
    char[] chars = query.ToCharArray();
    bool changed = false;

    for (int i = 0; i < chars.Length; i++)
    {
      if (char.IsControl(chars[i]))
      {
        chars[i] = ' ';
        changed = true;
      }
    }

    return changed ? new string(chars) : query;
  }

  internal static string NormalizeGroupFilter(string? groupFilter)
  {
    if (string.IsNullOrWhiteSpace(groupFilter))
    {
      return string.Empty;
    }

    string[] segments = groupFilter.Split(['.', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    return string.Join(" ", segments);
  }

  internal static string EscapeLikePattern(string input)
  {
    return input
      .Replace("\\", "\\\\", StringComparison.Ordinal)
      .Replace("%", "\\%", StringComparison.Ordinal)
      .Replace("_", "\\_", StringComparison.Ordinal);
  }
}
