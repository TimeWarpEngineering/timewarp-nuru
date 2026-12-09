#region Purpose
// SQLite-backed store for indexed CLI endpoints: persists capability catalogs and answers search queries.
#endregion

#region Design
// Search is SQLite FTS5 over pattern, description and CLI name, kept in step with the endpoints table
// by insert, update and delete triggers, so writers touch only endpoints. Indexing a CLI replaces all
// of its rows in one transaction, so a failed rebuild leaves the previous index intact. Schema
// creation is idempotent and lazy (InitializeAsync runs on first use), and a column added after the
// first release (clis.cli_path) is migrated in place; old rows keep a null path and rebuild falls
// back to the CLI name (rebuild runs the stored cli_path, not the capabilities name). Each endpoint's
// group_path is stored space-separated and its full JSON is kept in endpoint_json. The data source is injectable (":memory:") so tests never open the real
// ~/.nuru database. The class owns its connection and is disposed by its container.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): ClearIndexAsync deletes from endpoints and clis as two separate commands
//     with no transaction, while ClearCliAsync and IndexCliAsync use one. Is the lack of a
//     transaction in the clear-all path intended, or should a failure between the two deletes be
//     unable to leave clis rows without endpoints?
#endregion

namespace TimeWarp.Nuru.Search.Services;

public sealed partial class SearchIndex : IAsyncDisposable
{
  private readonly SqliteConnection SqliteConnection;
  private readonly ILogger<SearchIndex> Logger;
  private readonly string DataSource;
  private bool Initialized;

  public SearchIndex(ILogger<SearchIndex> logger) : this(logger, DatabasePath.GetIndexPath())
  {
  }

  internal SearchIndex(ILogger<SearchIndex> logger, string dataSource)
  {
    ArgumentNullException.ThrowIfNull(logger);
    ArgumentException.ThrowIfNullOrEmpty(dataSource);

    this.Logger = logger;
    this.DataSource = dataSource;
    SqliteConnectionStringBuilder sqliteConnectionStringBuilder = new() { DataSource = dataSource };
    SqliteConnection = new SqliteConnection(sqliteConnectionStringBuilder.ConnectionString);
  }

  public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
  {
    if (Initialized)
    {
      return;
    }

    await SqliteConnection.OpenAsync(cancellationToken).ConfigureAwait(false);

    await CreateSchemaAsync(cancellationToken).ConfigureAwait(false);
    Initialized = true;
    LogInitialized(Logger, DataSource);
  }

  [LoggerMessage(LogLevel.Information, "Search index initialized at {Path}")]
  private static partial void LogInitialized(ILogger logger, string path);

  private async Task CreateSchemaAsync(CancellationToken cancellationToken)
  {
    string createClisTable = """
      CREATE TABLE IF NOT EXISTS clis (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        name TEXT NOT NULL UNIQUE,
        cli_path TEXT,
        version TEXT NOT NULL,
        indexed_at TEXT NOT NULL,
        capabilities_json TEXT NOT NULL
      )
      """;

    string createEndpointsTable = """
      CREATE TABLE IF NOT EXISTS endpoints (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        cli_name TEXT NOT NULL,
        pattern TEXT NOT NULL,
        description TEXT,
        group_path TEXT NOT NULL,
        endpoint_json TEXT NOT NULL,
        FOREIGN KEY (cli_name) REFERENCES clis(name) ON DELETE CASCADE
      )
      """;

    string createFtsTable = """
      CREATE VIRTUAL TABLE IF NOT EXISTS endpoints_fts USING fts5(
        pattern,
        description,
        cli_name,
        content='endpoints',
        content_rowid='id',
        tokenize='porter unicode61'
      )
      """;

    string createInsertTrigger = """
      CREATE TRIGGER IF NOT EXISTS endpoints_ai AFTER INSERT ON endpoints BEGIN
        INSERT INTO endpoints_fts(rowid, pattern, description, cli_name)
        VALUES (new.id, new.pattern, COALESCE(new.description, ''), new.cli_name);
      END
      """;

    string createDeleteTrigger = """
      CREATE TRIGGER IF NOT EXISTS endpoints_ad AFTER DELETE ON endpoints BEGIN
        INSERT INTO endpoints_fts(endpoints_fts, rowid, pattern, description, cli_name)
        VALUES ('delete', old.id, old.pattern, COALESCE(old.description, ''), old.cli_name);
      END
      """;

    string createUpdateTrigger = """
      CREATE TRIGGER IF NOT EXISTS endpoints_au AFTER UPDATE ON endpoints BEGIN
        INSERT INTO endpoints_fts(endpoints_fts, rowid, pattern, description, cli_name)
        VALUES ('delete', old.id, old.pattern, COALESCE(old.description, ''), old.cli_name);
        INSERT INTO endpoints_fts(rowid, pattern, description, cli_name)
        VALUES (new.id, new.pattern, COALESCE(new.description, ''), new.cli_name);
      END
      """;

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createClisTable;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createEndpointsTable;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createFtsTable;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createInsertTrigger;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createDeleteTrigger;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = createUpdateTrigger;
      await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    await EnsureCliPathColumnAsync(cancellationToken).ConfigureAwait(false);
  }

  private async Task EnsureCliPathColumnAsync(CancellationToken cancellationToken)
  {
    await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
    {
      sqliteCommand.CommandText = "SELECT COUNT(*) FROM pragma_table_info('clis') WHERE name = 'cli_path'";
      long count = (long)(await sqliteCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);

      if (count > 0)
      {
        return;
      }
    }

    await using SqliteCommand alterSqliteCommand = SqliteConnection.CreateCommand();
    alterSqliteCommand.CommandText = "ALTER TABLE clis ADD COLUMN cli_path TEXT";
    await alterSqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task IndexCliAsync(
    string cliName,
    string version,
    string capabilitiesJson,
    IReadOnlyList<EndpointCapability> endpoints,
    string? cliPath = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(cliName);
    ArgumentNullException.ThrowIfNull(version);
    ArgumentNullException.ThrowIfNull(capabilitiesJson);
    ArgumentNullException.ThrowIfNull(endpoints);

    if (!Initialized)
    {
      await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    await using DbTransaction dbTransaction = await SqliteConnection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

    try
    {
      await DeleteCliEndpointsAsync(cliName, dbTransaction, cancellationToken).ConfigureAwait(false);

      await using (SqliteCommand sqliteCommand = SqliteConnection.CreateCommand())
      {
        sqliteCommand.Transaction = (SqliteTransaction)dbTransaction;
        sqliteCommand.CommandText = """
          INSERT OR REPLACE INTO clis (name, cli_path, version, indexed_at, capabilities_json)
          VALUES ($name, $cliPath, $version, $indexedAt, $capabilitiesJson)
          """;
        sqliteCommand.Parameters.AddWithValue("$name", cliName);
        sqliteCommand.Parameters.AddWithValue("$cliPath", cliPath ?? (object)DBNull.Value);
        sqliteCommand.Parameters.AddWithValue("$version", version);
        sqliteCommand.Parameters.AddWithValue("$indexedAt", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        sqliteCommand.Parameters.AddWithValue("$capabilitiesJson", capabilitiesJson);
        await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
      }

      foreach (EndpointCapability endpointCapability in endpoints)
      {
        await InsertEndpointAsync(cliName, endpointCapability, dbTransaction, cancellationToken).ConfigureAwait(false);
      }

      await dbTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      LogIndexedEndpoints(Logger, endpoints.Count, cliName);
    }
    catch
    {
      await dbTransaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
      throw;
    }
  }

  [LoggerMessage(LogLevel.Information, "Indexed {Count} endpoints for CLI {CliName}")]
  private static partial void LogIndexedEndpoints(ILogger logger, int count, string cliName);

  private async Task DeleteCliEndpointsAsync(string cliName, DbTransaction dbTransaction, CancellationToken cancellationToken)
  {
    await using SqliteCommand sqliteCommand = SqliteConnection.CreateCommand();
    sqliteCommand.Transaction = (SqliteTransaction)dbTransaction;
    sqliteCommand.CommandText = "DELETE FROM endpoints WHERE cli_name = $cliName";
    sqliteCommand.Parameters.AddWithValue("$cliName", cliName);
    await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

    await using SqliteCommand deleteClisSqliteCommand = SqliteConnection.CreateCommand();
    deleteClisSqliteCommand.Transaction = (SqliteTransaction)dbTransaction;
    deleteClisSqliteCommand.CommandText = "DELETE FROM clis WHERE name = $cliName";
    deleteClisSqliteCommand.Parameters.AddWithValue("$cliName", cliName);
    await deleteClisSqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
  }

  private async Task InsertEndpointAsync(
    string cliName,
    EndpointCapability endpointCapability,
    DbTransaction dbTransaction,
    CancellationToken cancellationToken)
  {
    await using SqliteCommand sqliteCommand = SqliteConnection.CreateCommand();
    sqliteCommand.Transaction = (SqliteTransaction)dbTransaction;
    sqliteCommand.CommandText = """
      INSERT INTO endpoints (cli_name, pattern, description, group_path, endpoint_json)
      VALUES ($cliName, $pattern, $description, $groupPath, $endpointJson)
      """;
    sqliteCommand.Parameters.AddWithValue("$cliName", cliName);
    sqliteCommand.Parameters.AddWithValue("$pattern", endpointCapability.Pattern);
    sqliteCommand.Parameters.AddWithValue("$description", endpointCapability.Description ?? (object)DBNull.Value);
    sqliteCommand.Parameters.AddWithValue("$groupPath", string.Join(" ", endpointCapability.GroupPath));
    sqliteCommand.Parameters.AddWithValue("$endpointJson", JsonSerializer.Serialize(endpointCapability, SearchIndexJsonContext.Default.EndpointCapability));
    await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<CliInfo>> ListClisAsync(CancellationToken cancellationToken = default)
  {
    if (!Initialized)
    {
      await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    List<CliInfo> clis = [];

    await using SqliteCommand sqliteCommand = SqliteConnection.CreateCommand();
    sqliteCommand.CommandText = """
      SELECT name, version, indexed_at,
             (SELECT COUNT(*) FROM endpoints WHERE cli_name = clis.name) as endpoint_count,
             cli_path
      FROM clis
      ORDER BY name
      """;

    await using SqliteDataReader sqliteDataReader = await sqliteCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
    while (await sqliteDataReader.ReadAsync(cancellationToken).ConfigureAwait(false))
    {
      clis.Add(new CliInfo
      {
        Name = sqliteDataReader.GetString(0),
        Version = sqliteDataReader.GetString(1),
        IndexedAt = DateTime.Parse(sqliteDataReader.GetString(2), CultureInfo.InvariantCulture),
        EndpointCount = sqliteDataReader.GetInt32(3),
        CliPath = await sqliteDataReader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : sqliteDataReader.GetString(4)
      });
    }

    return clis;
  }

  public async Task ClearIndexAsync(CancellationToken cancellationToken = default)
  {
    if (!Initialized)
    {
      await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    await using SqliteCommand sqliteCommand = SqliteConnection.CreateCommand();
    sqliteCommand.CommandText = "DELETE FROM endpoints";
    await sqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

    await using SqliteCommand deleteClisSqliteCommand = SqliteConnection.CreateCommand();
    deleteClisSqliteCommand.CommandText = "DELETE FROM clis";
    await deleteClisSqliteCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

    LogClearedAll(Logger);
  }

  [LoggerMessage(LogLevel.Information, "Cleared all indexed data")]
  private static partial void LogClearedAll(ILogger logger);

  public async Task ClearCliAsync(string cliName, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(cliName);

    if (!Initialized)
    {
      await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    await using DbTransaction dbTransaction = await SqliteConnection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

    try
    {
      await DeleteCliEndpointsAsync(cliName, dbTransaction, cancellationToken).ConfigureAwait(false);
      await dbTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      LogClearedCli(Logger, cliName);
    }
    catch
    {
      await dbTransaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
      throw;
    }
  }

  [LoggerMessage(LogLevel.Information, "Cleared index for CLI {CliName}")]
  private static partial void LogClearedCli(ILogger logger, string cliName);

  public async ValueTask DisposeAsync()
  {
    await SqliteConnection.CloseAsync().ConfigureAwait(false);
    await SqliteConnection.DisposeAsync().ConfigureAwait(false);
  }
}

public sealed class SearchResult
{
  public required string CliName { get; init; }

  public string? CliVersion { get; init; }

  public required string Pattern { get; init; }
  public string? Description { get; init; }
  public required string GroupPath { get; init; }
  public required EndpointCapability EndpointCapability { get; init; }
}

public sealed class CliInfo
{
  public required string Name { get; init; }
  public required string Version { get; init; }
  public required DateTime IndexedAt { get; init; }
  public required int EndpointCount { get; init; }

  public string? CliPath { get; init; }
}
