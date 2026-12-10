#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-search/timewarp-nuru-search.csproj

#region Purpose
// Pins the full-text search query sanitizer used before queries reach the SQLite FTS index.
#endregion

#region Design
// Control characters: an embedded U+0000 reaches SQLite as a C-string terminator, so FTS5 sees an unterminated
// quoted string and throws. Every control character is treated as a token separator.
// End-to-end FTS5 validity: the original bug was an uncaught SqliteException from real SQLite (MATCH '((*' and the
// like), so string-level assertions are not enough. Every sanitizer output must parse as a valid FTS5 MATCH expression.
// These tests use an in-memory database, because SearchIndex's path is hard-coded to ~/.nuru.
// SearchAsync returns early for empty sanitized queries. The end-to-end test only requires that no SqliteException is
// thrown; the result count is irrelevant.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Search
{

using TimeWarp.Nuru.Search.Services;

[TestTag("Search")]
public class FtsSanitizerTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<FtsSanitizerTests>();

  public static async Task Should_quote_single_open_paren()
  {
    string result = SearchIndex.SanitizeFtsQuery("(");

    result.ShouldBe("\"(\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_quote_multiple_asterisks()
  {
    string result = SearchIndex.SanitizeFtsQuery("***");

    result.ShouldBe("\"***\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_double_internal_double_quotes()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello\"world");

    result.ShouldBe("\"hello\"\"world\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_quote_normal_multi_word_query()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello world");

    result.ShouldBe("\"hello\"* \"world\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_for_whitespace_only()
  {
    string result = SearchIndex.SanitizeFtsQuery("   ");

    result.ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_for_empty_string()
  {
    string result = SearchIndex.SanitizeFtsQuery("");

    result.ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_keep_caret_as_literal()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello^world");

    result.ShouldBe("\"hello^world\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_keep_brackets_as_literal()
  {
    string result = SearchIndex.SanitizeFtsQuery("[test]");

    result.ShouldBe("\"[test]\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_mixed_special_chars()
  {
    string result = SearchIndex.SanitizeFtsQuery("(hello)");

    result.ShouldBe("\"(hello)\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_treat_nul_as_token_separator()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello\0world");

    result.ShouldBe("\"hello\"* \"world\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_treat_c0_controls_as_token_separators()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello\u0001\u001fworld\tagain\r\nlast");

    result.ShouldBe("\"hello\"* \"world\"* \"again\"* \"last\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_treat_c1_controls_and_delete_as_token_separators()
  {
    string result = SearchIndex.SanitizeFtsQuery("hello\u007fworld\u0085last");

    result.ShouldBe("\"hello\"* \"world\"* \"last\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_for_control_only_query()
  {
    string result = SearchIndex.SanitizeFtsQuery("\0\0\u0001");

    result.ShouldBe("");

    await Task.CompletedTask;
  }

  public static async Task Should_leave_query_without_controls_unchanged()
  {
    string input = "hello world";
    string result = SearchIndex.SanitizeFtsQuery(input);

    result.ShouldBe("\"hello\"* \"world\"*");

    await Task.CompletedTask;
  }

  public static async Task Should_escape_percent_in_like_pattern()
  {
    string result = SearchIndex.EscapeLikePattern("100%");

    result.ShouldBe("100\\%");

    await Task.CompletedTask;
  }

  private static async Task AssertFtsQueryExecutes(string userInput)
  {
    string sanitized = SearchIndex.SanitizeFtsQuery(userInput);
    if (string.IsNullOrEmpty(sanitized))
    {
      return;
    }

    await using Microsoft.Data.Sqlite.SqliteConnection sqliteConnection = new("Data Source=:memory:");
    await sqliteConnection.OpenAsync();

    await using (Microsoft.Data.Sqlite.SqliteCommand createSqliteCommand = sqliteConnection.CreateCommand())
    {
      createSqliteCommand.CommandText = "CREATE VIRTUAL TABLE fts USING fts5(content)";
      await createSqliteCommand.ExecuteNonQueryAsync();
    }

    await using (Microsoft.Data.Sqlite.SqliteCommand insertSqliteCommand = sqliteConnection.CreateCommand())
    {
      insertSqliteCommand.CommandText = "INSERT INTO fts(content) VALUES ('hello world sample content')";
      await insertSqliteCommand.ExecuteNonQueryAsync();
    }

    await using Microsoft.Data.Sqlite.SqliteCommand querySqliteCommand = sqliteConnection.CreateCommand();
    querySqliteCommand.CommandText = "SELECT count(*) FROM fts WHERE fts MATCH $q";
    querySqliteCommand.Parameters.AddWithValue("$q", sanitized);

    await querySqliteCommand.ExecuteScalarAsync();
  }

  public static async Task Should_execute_fts_query_for_open_paren() =>
    await AssertFtsQueryExecutes("(");

  public static async Task Should_execute_fts_query_for_asterisks() =>
    await AssertFtsQueryExecutes("***");

  public static async Task Should_execute_fts_query_for_embedded_quotes() =>
    await AssertFtsQueryExecutes("hello\"world");

  public static async Task Should_execute_fts_query_for_fts_operators() =>
    await AssertFtsQueryExecutes("NOT AND OR NEAR");

  public static async Task Should_execute_fts_query_for_normal_words() =>
    await AssertFtsQueryExecutes("hello world");

  public static async Task Should_execute_fts_query_for_punctuation_soup() =>
    await AssertFtsQueryExecutes("^ [ ] ( ) : - \" '");

  public static async Task Should_execute_fts_query_for_embedded_nul() =>
    await AssertFtsQueryExecutes("hello\0world");

  public static async Task Should_execute_fts_query_for_leading_and_trailing_nul() =>
    await AssertFtsQueryExecutes("\0hello\0");

  public static async Task Should_execute_fts_query_for_control_soup() =>
    await AssertFtsQueryExecutes("\u0001\u0002hello\u001f\u007f\u0085world\0");

  public static async Task Should_escape_underscore_in_like_pattern()
  {
    string result = SearchIndex.EscapeLikePattern("my_cli");

    result.ShouldBe("my\\_cli");

    await Task.CompletedTask;
  }

  public static async Task Should_escape_backslash_in_like_pattern()
  {
    string result = SearchIndex.EscapeLikePattern("path\\to");

    result.ShouldBe("path\\\\to");

    await Task.CompletedTask;
  }

  public static async Task Should_not_modify_plain_like_pattern()
  {
    string result = SearchIndex.EscapeLikePattern("mygroup");

    result.ShouldBe("mygroup");

    await Task.CompletedTask;
  }
}

}
