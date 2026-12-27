#region Purpose
// The fleet pull request build decision (kanban task 595): does this pull
// request need build and test? One implementation, shipped to every repo's
// dev CLI as DevCli content, so a rule change reaches every repo through the
// TimeWarp.Nuru.DevCli pin instead of hand copies.
#endregion
#region Design
// RequiresBuild extends ganda's WorkflowChangeFilter.RequiresBuild
// (timewarp-ganda source/timewarp-ganda/services/workflow-change-filter.cs).
// A pull request skips build and test only when every changed path is a
// declared non-build path: kanban/**, documentation/**, assets/**, notes/**,
// .github/** except workflows and actions, a file named .gitignore, or a path
// ending in .md outside source/, tests/, tools/, and msbuild/. Those four roots
// always build, markdown included. .editorconfig builds (warnings are errors).
// An empty diff does not require a build. An empty or whitespace path does.
//
// Repo additions (PullRequestBuildConfig, dev.jsonc "pullRequestBuild") slot
// into that order without loosening it:
//   1. .github/workflows/** and .github/actions/** build.
//   2. The protected roots build.
//   3. The repo's BuildPaths build.
//   4. The default non-build paths skip.
//   5. A file named .editorconfig builds.
//   6. The repo's NonBuildPaths skip.
//   7. .gitignore and markdown skip; anything else builds.
// Steps 1, 2 and 5 come before step 6, so no repo entry can make the
// protected roots, workflows, local actions, or .editorconfig non-build.
// Step 5 follows step 4 to preserve the default non-build exceptions.
//
// DecideAsync is the one call a repo's workflow command makes. It reads
// GITHUB_EVENT_NAME and GITHUB_EVENT_PATH, takes pull_request.base.sha and
// head.sha from the event, runs git diff --name-only --no-renames base...head
// in the repo root, reads pullRequestBuild from the dev.jsonc DevCliConfigLocator
// selects (.tools/timewarp/dev-cli/dev.jsonc, else the pilot .tools/devcli/dev.jsonc,
// else the legacy .timewarp/dev.jsonc; tasks 630-002 and 632), and applies the rule. The path it is given may be nested inside the
// repository or a linked worktree: the locator resolves the root (a .git
// directory or file), and the diff and the config both use that root. When more
// than one config file exists and they differ, the decision message ends with the locator's
// diagnostic; the highest-precedence file still decides and nothing is merged.
// DecideFromRepositoryAsync is the same call with the event inputs as arguments. --no-renames lists both sides of a move: with rename
// detection on, --name-only prints only the destination, so a file moved from
// source/ into documentation/ would skip the build (task 605, the same reason
// release-command.guards.cs passes it).
// Every path that cannot answer builds: a push, a release, a dispatch, a local
// run (no event name), an unreadable event, a failed diff, an unreadable or
// invalid dev.jsonc (the message names the selected file). Only a definite
// all-non-build diff skips. A change that adds, edits, or moves any config
// file builds, including a move into .tools/timewarp/: neither .timewarp/ nor
// .tools/ is a default non-build path.
// The checkout needs the history between base and head (fetch-depth: 0) for
// the three-dot diff; a shallow checkout fails the diff and so builds.
//
// TryReadPullRequestShas needs pull_request.base.sha and head.sha as hex strings of 7 to 64
// characters; ListChangedPathsAsync returns null for anything else, so a malformed value never
// reaches the git command line. Paths are normalized (backslashes to slashes, leading ./
// dropped) before matching. The two-argument DecideAsync takes every input explicitly, for tests
// and for callers that already hold the config.
#endregion

namespace DevCli;

internal sealed record PullRequestBuildDecision(
  bool RequiresBuild,
  string Message,
  IReadOnlyList<string> ChangedPaths);

internal static class PullRequestBuildClassifier
{
  public const string PullRequestEventName = "pull_request";

  public const string SkipMessage =
    "Pull request changes only declared non-build paths. Skipping build and test. The rule is PullRequestBuildClassifier (TimeWarp.Nuru.DevCli).";

  public static IReadOnlyList<string> ProtectedBuildRoots { get; } = ["source", "tests", "tools", "msbuild"];

  public static IReadOnlyList<string> DefaultNonBuildRoots { get; } = ["kanban", "documentation", "assets", "notes", ".github"];

  private const string ActionsRoot = ".github/actions";
  private const string WorkflowsRoot = ".github/workflows";

  public static Task<PullRequestBuildDecision> DecideAsync(
    string repoRoot,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    return DecideFromRepositoryAsync(
      repoRoot,
      Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME"),
      Environment.GetEnvironmentVariable("GITHUB_EVENT_PATH"),
      cancellationToken);
  }

  public static async Task<PullRequestBuildDecision> DecideFromRepositoryAsync(
    string startPath,
    string? eventName,
    string? eventPath,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(startPath);
    if (!IsPullRequest(eventName))
    {
      return NotPullRequest(eventName);
    }

    string repoRoot = DevCliConfigLocator.FindRepoRoot(startPath) ?? startPath;
    DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.LocateInRoot(repoRoot);
    PullRequestBuildConfig? pullRequestBuildConfig;
    try
    {
      pullRequestBuildConfig = await ReadConfigAsync(devCliConfigLocation, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
    {
      return WithDiagnostic(
        Build($"{devCliConfigLocation.RelativePath} could not be read ({exception.Message}). Full build."),
        devCliConfigLocation.Diagnostic);
    }

    PullRequestBuildDecision pullRequestBuildDecision = await DecideAsync(
      repoRoot,
      eventName,
      eventPath,
      pullRequestBuildConfig,
      cancellationToken).ConfigureAwait(false);
    return WithDiagnostic(pullRequestBuildDecision, devCliConfigLocation.Diagnostic);
  }

  public static async Task<PullRequestBuildDecision> DecideAsync(
    string repoRoot,
    string? eventName,
    string? eventPath,
    PullRequestBuildConfig? pullRequestBuildConfig,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    if (!IsPullRequest(eventName))
    {
      return NotPullRequest(eventName);
    }

    string? invalid = FindInvalidEntry(pullRequestBuildConfig);
    if (invalid is not null)
    {
      return Build($"dev.jsonc pullRequestBuild entry '{invalid}' is not a path, 'dir/**', or 'dir/'. Full build.");
    }

    if (string.IsNullOrWhiteSpace(eventPath))
    {
      return Build("GITHUB_EVENT_PATH is not set. Full build.");
    }

    string json;
    try
    {
      json = await File.ReadAllTextAsync(eventPath, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return Build($"The GitHub event file {eventPath} could not be read ({exception.Message}). Full build.");
    }

    if (!TryReadPullRequestShas(json, out string baseSha, out string headSha))
    {
      return Build("The GitHub event has no pull_request.base.sha and head.sha. Full build.");
    }

    IReadOnlyList<string>? changed = await ListChangedPathsAsync(repoRoot, baseSha, headSha, cancellationToken)
      .ConfigureAwait(false);
    if (changed is null)
    {
      return Build($"git diff --name-only --no-renames {baseSha}...{headSha} failed. Full build.");
    }

    string? buildPath = FirstBuildPath(changed, pullRequestBuildConfig);
    if (buildPath is not null)
    {
      return new PullRequestBuildDecision(true, $"Build path changed: {buildPath}. Full build.", changed);
    }

    return new PullRequestBuildDecision(false, $"{SkipMessage} ({changed.Count} changed paths)", changed);
  }

  public static bool RequiresBuild(IEnumerable<string> relativePaths) => RequiresBuild(relativePaths, null);

  public static bool RequiresBuild(IEnumerable<string> relativePaths, PullRequestBuildConfig? pullRequestBuildConfig)
  {
    ArgumentNullException.ThrowIfNull(relativePaths);
    return FirstBuildPath(relativePaths, pullRequestBuildConfig) is not null;
  }

  public static bool TryReadPullRequestShas(string? json, out string baseSha, out string headSha)
  {
    baseSha = "";
    headSha = "";
    if (string.IsNullOrWhiteSpace(json))
    {
      return false;
    }

    try
    {
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(json);
      System.Text.Json.JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != System.Text.Json.JsonValueKind.Object
        || !root.TryGetProperty("pull_request", out System.Text.Json.JsonElement pullRequest)
        || pullRequest.ValueKind != System.Text.Json.JsonValueKind.Object)
      {
        return false;
      }

      return TrySha(pullRequest, "base", out baseSha) && TrySha(pullRequest, "head", out headSha);
    }
    catch (System.Text.Json.JsonException)
    {
      baseSha = "";
      headSha = "";
      return false;
    }
  }

  public static async Task<IReadOnlyList<string>?> ListChangedPathsAsync(
    string repoRoot,
    string baseSha,
    string headSha,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    ArgumentNullException.ThrowIfNull(baseSha);
    ArgumentNullException.ThrowIfNull(headSha);
    if (!IsSha(baseSha) || !IsSha(headSha))
    {
      return null;
    }

    CommandOutput commandOutput;
    try
    {
      commandOutput = await Shell.Builder("git")
        .WithArguments("diff", "--name-only", "--no-renames", baseSha + "..." + headSha)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }

    if (commandOutput.ExitCode != 0)
    {
      return null;
    }

    string text = commandOutput.Stdout
      .Replace("\r\n", "\n", StringComparison.Ordinal)
      .Replace('\r', '\n');
    List<string> paths = [];
    foreach (string line in text.Split('\n'))
    {
      string trimmed = line.Trim();
      if (trimmed.Length > 0)
      {
        paths.Add(trimmed);
      }
    }

    return paths;
  }

  private static bool IsPullRequest(string? eventName) =>
    string.Equals(eventName, PullRequestEventName, StringComparison.Ordinal);

  private static PullRequestBuildDecision NotPullRequest(string? eventName) =>
    string.IsNullOrEmpty(eventName)
      ? Build("No GITHUB_EVENT_NAME (local run). Full build.")
      : Build($"Event {eventName} is not a pull request. Full build.");

  private static PullRequestBuildDecision Build(string message) => new(true, message, []);

  private static PullRequestBuildDecision WithDiagnostic(PullRequestBuildDecision pullRequestBuildDecision, string? diagnostic) =>
    diagnostic is null
      ? pullRequestBuildDecision
      : pullRequestBuildDecision with { Message = pullRequestBuildDecision.Message + Environment.NewLine + diagnostic };

  private static async Task<PullRequestBuildConfig?> ReadConfigAsync(
    DevCliConfigLocation devCliConfigLocation,
    CancellationToken cancellationToken)
  {
    if (devCliConfigLocation.ConfigPath is null)
    {
      return null;
    }

    string json = await File.ReadAllTextAsync(devCliConfigLocation.ConfigPath, cancellationToken).ConfigureAwait(false);
    return RepoConfigService.Parse(json).PullRequestBuildConfig;
  }

  private static string? FirstBuildPath(IEnumerable<string> relativePaths, PullRequestBuildConfig? pullRequestBuildConfig)
  {
    foreach (string raw in relativePaths)
    {
      if (!IsNonBuildPath(raw, pullRequestBuildConfig))
      {
        return raw;
      }
    }

    return null;
  }

  private static bool IsNonBuildPath(string? raw, PullRequestBuildConfig? pullRequestBuildConfig)
  {
    string? path = Normalize(raw);
    if (path is null)
    {
      return false;
    }

    if (IsUnder(path, WorkflowsRoot) || IsUnder(path, ActionsRoot))
    {
      return false;
    }

    foreach (string root in ProtectedBuildRoots)
    {
      if (IsUnder(path, root))
      {
        return false;
      }
    }

    if (MatchesAny(path, pullRequestBuildConfig?.BuildPaths))
    {
      return false;
    }

    foreach (string root in DefaultNonBuildRoots)
    {
      if (path.StartsWith(root + "/", StringComparison.Ordinal))
      {
        return true;
      }
    }

    string name = FileName(path);
    if (string.Equals(name, ".editorconfig", StringComparison.Ordinal))
    {
      return false;
    }

    if (MatchesAny(path, pullRequestBuildConfig?.NonBuildPaths))
    {
      return true;
    }

    if (string.Equals(name, ".gitignore", StringComparison.Ordinal))
    {
      return true;
    }

    return name.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
  }

  private static string? Normalize(string? raw)
  {
    if (string.IsNullOrWhiteSpace(raw))
    {
      return null;
    }

    string path = raw.Replace('\\', '/').Trim();
    if (path.StartsWith("./", StringComparison.Ordinal))
    {
      path = path[2..];
    }

    return path.Length == 0 ? null : path;
  }

  private static string FileName(string path)
  {
    int slash = path.LastIndexOf('/');
    return slash >= 0 ? path[(slash + 1)..] : path;
  }

  private static bool IsUnder(string path, string root) =>
    string.Equals(path, root, StringComparison.Ordinal)
    || path.StartsWith(root + "/", StringComparison.Ordinal);

  private static bool MatchesAny(string path, IReadOnlyList<string>? entries)
  {
    if (entries is null)
    {
      return false;
    }

    foreach (string entry in entries)
    {
      string? root = EntryRoot(entry);
      if (root is not null && IsUnder(path, root))
      {
        return true;
      }
    }

    return false;
  }

  private static string? EntryRoot(string? entry)
  {
    string? root = Normalize(entry);
    if (root is null)
    {
      return null;
    }

    if (root.EndsWith("/**", StringComparison.Ordinal))
    {
      root = root[..^3];
    }

    root = root.TrimEnd('/');
    if (root.Length == 0 || root.Contains('*', StringComparison.Ordinal) || root.Contains('?', StringComparison.Ordinal))
    {
      return null;
    }

    return root;
  }

  private static string? FindInvalidEntry(PullRequestBuildConfig? pullRequestBuildConfig)
  {
    if (pullRequestBuildConfig is null)
    {
      return null;
    }

    return FirstInvalidEntry(pullRequestBuildConfig.BuildPaths) ?? FirstInvalidEntry(pullRequestBuildConfig.NonBuildPaths);
  }

  private static string? FirstInvalidEntry(IReadOnlyList<string>? entries)
  {
    if (entries is null)
    {
      return null;
    }

    foreach (string? entry in entries)
    {
      if (EntryRoot(entry) is null)
      {
        return entry ?? "null";
      }
    }

    return null;
  }

  private static bool TrySha(System.Text.Json.JsonElement pullRequest, string side, out string sha)
  {
    sha = "";
    if (!pullRequest.TryGetProperty(side, out System.Text.Json.JsonElement element)
      || element.ValueKind != System.Text.Json.JsonValueKind.Object
      || !element.TryGetProperty("sha", out System.Text.Json.JsonElement shaElement)
      || shaElement.ValueKind != System.Text.Json.JsonValueKind.String)
    {
      return false;
    }

    string? value = shaElement.GetString();
    if (value is null || !IsSha(value))
    {
      return false;
    }

    sha = value;
    return true;
  }

  private static bool IsSha(string value)
  {
    if (value.Length is < 7 or > 64)
    {
      return false;
    }

    foreach (char character in value)
    {
      bool hex = character is (>= '0' and <= '9') or (>= 'a' and <= 'f') or (>= 'A' and <= 'F');
      if (!hex)
      {
        return false;
      }
    }

    return true;
  }
}
