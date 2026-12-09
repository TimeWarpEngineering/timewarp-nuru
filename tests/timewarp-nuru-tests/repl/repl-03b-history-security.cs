#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that sensitive commands are excluded from REPL history via the ignore-command rules.
#endregion

#region Design
// Should_save_history_with_restricted_permissions uses a temp tree so the real ~/.nuru is never touched.
// Save must create parent directories as 0700 and the history file as 0600 on Unix, and replacing an
// existing permissive file must harden it to 0600. Windows relies on profile ACLs.
// clear-history is never added to history, so it does not appear after the clear.
// Patterns with regex special characters are escaped, so they match literally. Patterns like *apikey* and
// *token* must match shapes that miss the other wildcard forms.
// A helper subclass exposes ReplSession's ShouldIgnoreCommand method for testing.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.HistorySecurity
{
  [TestTag("REPL")]
  public class ShouldIgnoreCommandTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ShouldIgnoreCommandTests>();

  private static ReplSessionHelper? Helper;

  public static async Task Setup()
  {
    Helper = new ReplSessionHelper();
    await Task.CompletedTask;
  }

  public static async Task CleanUp()
  {
    Helper = null;
    await Task.CompletedTask;
  }

  public static async Task Should_block_common_secrets_with_default_patterns()
  {
    ReplOptions options = new();
    List<string> testCommands =
    [
      "login --password secret123",
      "set apikey=ABC",
      "deploy --token xyz",
      "export SECRET_KEY=value",
      "configure --credential admin",
      "curl -H 'Authorization: Bearer eyJhbGciOi'",
      "export Authorization=secret-value",
      "set api_key=ABC123",
      "set api-key=ABC123",
      "openai sk-proj-abcdefghijklmnopqrstuvwxyz"
    ];

    foreach (string cmd in testCommands)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Command should be blocked: {cmd}");
    }

    await Task.CompletedTask;
  }

  [Input("PASSWORD=123")]
  [Input("Password=456")]
  [Input("password=789")]
  [Input("PaSsWoRd=000")]
  public static async Task Should_match_case_insensitive_patterns(string caseVariant)
  {
    ReplOptions options = new();

    bool isBlocked = Helper!.ShouldIgnoreCommand(caseVariant, options);

    isBlocked.ShouldBeTrue($"Case variant should be blocked: {caseVariant}");

    await Task.CompletedTask;
  }

  public static async Task Should_match_wildcard_asterisk_patterns()
  {
    ReplOptions options = new() { HistoryIgnorePatterns = ["*secret*"] };
    string[] shouldMatch = ["secret", "mysecret", "secretvalue", "has_secret_in_middle"];
    string[] shouldNotMatch = ["secure", "secrecy", "sacred"];

    foreach (string cmd in shouldMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Should match '*secret*': {cmd}");
    }

    foreach (string cmd in shouldNotMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeFalse($"Should NOT match '*secret*': {cmd}");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_match_wildcard_question_mark_patterns()
  {
    ReplOptions options = new() { HistoryIgnorePatterns = ["log?n"] };
    string[] shouldMatch = ["login", "log1n", "logXn", "loggn"];
    string[] shouldNotMatch = ["logiin", "lon", "log123n", "logn"];

    foreach (string cmd in shouldMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Should match 'log?n': {cmd}");
    }

    foreach (string cmd in shouldNotMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeFalse($"Should NOT match 'log?n': {cmd}");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_filter_with_custom_patterns()
  {
    ReplOptions options = new()
    {
      HistoryIgnorePatterns = ["deploy prod*", "*staging*", "test-*-command"]
    };

    string[] shouldBlock =
    [
    "deploy production",
      "deploy prod --force",
      "test staging env",
      "staging-server",
      "test-abc-command"
    ];

    string[] shouldAllow =
    [
    "deploy dev",
      "production deploy",
      "test",
      "command-test"
    ];

    foreach (string cmd in shouldBlock)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Should block: {cmd}");
    }

    foreach (string cmd in shouldAllow)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeFalse($"Should allow: {cmd}");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_allow_all_commands_with_null_or_empty_patterns()
  {
    ReplOptions nullOptions = new() { HistoryIgnorePatterns = null };
    bool nullBlocks = Helper!.ShouldIgnoreCommand("password=123", nullOptions);

    ReplOptions emptyOptions = new() { HistoryIgnorePatterns = [] };
    bool emptyBlocks = Helper!.ShouldIgnoreCommand("secret=456", emptyOptions);

    nullBlocks.ShouldBeFalse("Null patterns should allow all commands");
    emptyBlocks.ShouldBeFalse("Empty patterns should allow all commands");

    await Task.CompletedTask;
  }

  public static async Task Should_escape_special_regex_characters()
  {
    ReplOptions options = new() { HistoryIgnorePatterns = ["login.*", "test[123]", "end$"] };

    string[] shouldMatchExact = ["login.*", "test[123]", "end$"];

    string[] shouldNotMatch = ["loginABC", "test1", "test2", "test3", "end", "endX"];

    foreach (string cmd in shouldMatchExact)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Should match exactly: {cmd}");
    }

    foreach (string cmd in shouldNotMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeFalse($"Should NOT match: {cmd}");
    }

    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_perform_pattern_matching_efficiently()
  {
    ReplOptions options = new()
    {
      HistoryIgnorePatterns =
    [
        "*password*", "*secret*", "*token*", "*apikey*", "*credential*",
          "deploy prod*", "test staging*", "backup *", "restore *"
    ]
    };

    Stopwatch stopwatch = Stopwatch.StartNew();
    for (int i = 0; i < 1000; i++)
    {
      _ = Helper!.ShouldIgnoreCommand($"command{i}", options);
      _ = Helper!.ShouldIgnoreCommand($"password{i}", options);
    }

    stopwatch.Stop();

    double perCheck = stopwatch.ElapsedMilliseconds / 2000.0;
    perCheck.ShouldBeLessThan(1.0, $"Performance too slow: {perCheck:F3}ms per check");

    await Task.CompletedTask;
  }

  public static async Task Should_match_combined_wildcard_patterns()
  {
    ReplOptions options = new() { HistoryIgnorePatterns = ["deploy?prod*", "*-secret-*"] };

    string[] shouldMatch =
    [
    "deploy-production",
      "deploy_prod",
      "deploy1prod_server",
      "test-secret-value",
      "my-secret-key"
    ];

    string[] shouldNotMatch =
    [
    "deploy-dev",
      "deployproduction",
      "secret-value",
      "test-secure-value"
    ];

    foreach (string cmd in shouldMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeTrue($"Should match pattern: {cmd}");
    }

    foreach (string cmd in shouldNotMatch)
    {
      bool isBlocked = Helper!.ShouldIgnoreCommand(cmd, options);
      isBlocked.ShouldBeFalse($"Should NOT match pattern: {cmd}");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_have_correct_default_patterns()
  {
    ReplOptions defaultOptions = new();
    string[] expectedDefaults =
    [
      "*password*",
      "*secret*",
      "*token*",
      "*apikey*",
      "*api_key*",
      "*api-key*",
      "*credential*",
      "*bearer*",
      "*authorization*",
      "*sk-*",
      "clear-history"
    ];

    defaultOptions.HistoryIgnorePatterns.ShouldNotBeNull("Default patterns should not be null");

    foreach (string pattern in expectedDefaults)
    {
      defaultOptions.HistoryIgnorePatterns.ShouldContain(pattern,
          $"Default patterns should contain: {pattern}");
    }

    await Task.CompletedTask;
  }

  public static async Task Should_block_clear_history_command()
  {
    ReplOptions options = new();

    bool isBlocked = Helper!.ShouldIgnoreCommand("clear-history", options);

    isBlocked.ShouldBeTrue("clear-history command should be blocked from history");

    await Task.CompletedTask;
  }

  public static async Task Should_save_history_file_owner_only_on_unix()
  {
    if (OperatingSystem.IsWindows())
    {
      return;
    }

    const UnixFileMode ownerOnlyDirectory =
      UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    const UnixFileMode ownerOnlyFile =
      UnixFileMode.UserRead | UnixFileMode.UserWrite;

    string root = Path.Combine(Path.GetTempPath(), $"nuru-repl-03b-{Guid.NewGuid():N}");
    string nuruDir = Path.Combine(root, ".nuru");
    string historyDir = Path.Combine(nuruDir, "history");
    string historyPath = Path.Combine(historyDir, "test-app");

    try
    {
      ReplOptions options = new()
      {
        HistoryFilePath = historyPath,
        HistoryIgnorePatterns = []
      };
      ReplHistory history = new(options, Helper!.Terminal);
      history.Add("echo hello");
      history.Save();

      Directory.Exists(nuruDir).ShouldBeTrue();
      Directory.Exists(historyDir).ShouldBeTrue();
      File.Exists(historyPath).ShouldBeTrue();
      File.GetUnixFileMode(nuruDir).ShouldBe(ownerOnlyDirectory);
      File.GetUnixFileMode(historyDir).ShouldBe(ownerOnlyDirectory);
      File.GetUnixFileMode(historyPath).ShouldBe(ownerOnlyFile);

      File.SetUnixFileMode(historyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite |
        UnixFileMode.GroupRead | UnixFileMode.OtherRead);
      history.Add("echo again");
      history.Save();
      File.GetUnixFileMode(historyPath).ShouldBe(ownerOnlyFile);
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }
  }

  internal sealed class ReplSessionHelper
  {
    private readonly NuruApp App;
    private readonly ILoggerFactory LoggerFactoryInstance;

    public ITerminal Terminal => App.Terminal;

    public ReplSessionHelper()
    {
      App = NuruApp.CreateBuilder().Build();
      LoggerFactoryInstance = LoggerFactory.Create(_ => { });
    }

    public bool ShouldIgnoreCommand(string command, ReplOptions options)
    {
      ReplHistory replHistory = new(options, App.Terminal);
      return replHistory.ShouldIgnore(command);
    }
  }
}
