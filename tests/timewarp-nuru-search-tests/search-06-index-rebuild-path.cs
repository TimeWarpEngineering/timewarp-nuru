#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-search/timewarp-nuru-search.csproj

#region Purpose
// Pins that the search index stores the executed path beside the capabilities name, so `index rebuild
// --all` runs the path (task 482-011).
#endregion

#region Design
// The index used to store only capabilities.Name and `index rebuild --all` ran that name as a process, so a CLI
// indexed by full path whose file name differs from its capabilities name could never be rebuilt. The executed path is
// now stored beside the name, and --all runs the path.
// The fake executable's file name deliberately differs from the capabilities name. "mycli" is not on PATH, so running
// the capabilities name would fail and leave 1.0.0 in place.
// `search --cli` takes the capabilities name or the executable file name.
// A legacy JSON cache is discarded before storing new entries.
// Tests use an in-memory index and a fake executable in a temp directory, so ~/.nuru is never touched.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Search
{

using System.Runtime.Versioning;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using TimeWarp.Nuru.Search.Endpoints;
using TimeWarp.Nuru.Search.Services;
using TimeWarp.Terminal;

[TestTag("Search")]
public class IndexRebuildPathTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<IndexRebuildPathTests>();

  private const string CapabilitiesName = "mycli";

  [UnsupportedOSPlatform("windows")]
  private static string WriteFakeCli(string directory, string version)
  {
    string path = Path.Combine(directory, "fake-tool-482-011");
    string json = $$"""
      {"name":"{{CapabilitiesName}}","version":"{{version}}","endpoints":[{"pattern":"deploy {env}","groupPath":[],"description":"Deploy hello world","kind":"command","parameters":[],"options":[]}]}
      """;

    File.WriteAllText(path, $"#!/bin/sh\ncat <<'JSON'\n{json}\nJSON\n");
    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    return path;
  }

  private static IndexRebuildCommand.Handler CreateHandler(SearchIndex searchIndex, TestTerminal testTerminal) =>
    new(searchIndex, new CapabilitiesClient(NullLogger<CapabilitiesClient>.Instance), testTerminal);

  public static async Task Should_store_executed_path_and_rebuild_all_from_it()
  {
    if (OperatingSystem.IsWindows())
    {
      return;
    }

    string directory = Path.Combine(Path.GetTempPath(), $"nuru-search-482-011-{Guid.NewGuid():N}");
    Directory.CreateDirectory(directory);

    try
    {
      string cliPath = WriteFakeCli(directory, "1.0.0");
      await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
      using TestTerminal testTerminal = new();
      IndexRebuildCommand.Handler handler = CreateHandler(searchIndex, testTerminal);

      await handler.Handle(new IndexRebuildCommand { Cli = cliPath }, CancellationToken.None);

      IReadOnlyList<CliInfo> clis = await searchIndex.ListClisAsync();
      clis.Count.ShouldBe(1);
      clis[0].Name.ShouldBe(CapabilitiesName);
      clis[0].CliPath.ShouldBe(Path.GetFullPath(cliPath));
      clis[0].Version.ShouldBe("1.0.0");

      await searchIndex.IndexCliAsync("absent", "1.0.0", [], Path.Combine(directory, "missing"));
      WriteFakeCli(directory, "2.0.0");
      await handler.Handle(new IndexRebuildCommand { All = true }, CancellationToken.None);

      testTerminal.OutputContains("1 succeeded, 1 failed").ShouldBeTrue(testTerminal.Output);
      clis = (await searchIndex.ListClisAsync()).Where(cliInfo => cliInfo.Name == CapabilitiesName).ToArray();
      clis.Count.ShouldBe(1);
      clis[0].Version.ShouldBe("2.0.0");
      clis[0].CliPath.ShouldBe(Path.GetFullPath(cliPath));

      (await searchIndex.SearchAsync("deploy", CapabilitiesName)).Count.ShouldBe(1);
      (await searchIndex.SearchAsync("deploy", Path.GetFileName(cliPath))).Count.ShouldBe(1);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task Should_return_no_capabilities_for_missing_program()
  {
    CapabilitiesClient capabilitiesClient = new(NullLogger<CapabilitiesClient>.Instance);
    (await capabilitiesClient.GetCapabilitiesAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")))).ShouldBeNull();
  }

  public static async Task Should_leave_path_null_when_indexed_without_one()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");

    await searchIndex.IndexCliAsync(CapabilitiesName, "1.0.0", []);

    IReadOnlyList<CliInfo> clis = await searchIndex.ListClisAsync();
    clis.Count.ShouldBe(1);
    clis[0].CliPath.ShouldBeNull();
  }

  public static async Task Should_replace_legacy_json_cache()
  {
    string databasePath = Path.Combine(Path.GetTempPath(), $"nuru-search-482-011-{Guid.NewGuid():N}.db");

    try
    {
      await using (SqliteConnection legacySqliteConnection = new($"Data Source={databasePath};Pooling=False"))
      {
        await legacySqliteConnection.OpenAsync();
        await using SqliteCommand sqliteCommand = legacySqliteConnection.CreateCommand();
        sqliteCommand.CommandText = """
          CREATE TABLE clis (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL UNIQUE,
            version TEXT NOT NULL,
            indexed_at TEXT NOT NULL,
            capabilities_json TEXT NOT NULL
          );
          INSERT INTO clis (name, version, indexed_at, capabilities_json)
          VALUES ('oldcli', '0.1.0', '2026-01-01T00:00:00.0000000Z', '{}');
          """;
        await sqliteCommand.ExecuteNonQueryAsync();
      }

      await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, databasePath);

      IReadOnlyList<CliInfo> clis = await searchIndex.ListClisAsync();
      clis.Count.ShouldBe(0);

      await searchIndex.IndexCliAsync("newcli", "1.0.0", [], "/opt/tools/newcli");
      clis = await searchIndex.ListClisAsync();
      clis.Single(cliInfo => cliInfo.Name == "newcli").CliPath.ShouldBe("/opt/tools/newcli");
    }
    finally
    {
      SqliteConnection.ClearAllPools();
      File.Delete(databasePath);
    }
  }
}

}
