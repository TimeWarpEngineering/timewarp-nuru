#region Purpose
// Per-repo additions to the pull request build rule (kanban task 595).
// Deserialized from dev.jsonc (DevCliConfigLocator: .tools/timewarp/dev-cli/dev.jsonc, else the
// pilot .tools/devcli/dev.jsonc, else the legacy .timewarp/dev.jsonc) under the "pullRequestBuild" key and
// read by PullRequestBuildClassifier.DecideAsync.
#endregion
#region Design
// The extension lives in dev.jsonc, not in a caller argument, so the consumer's
// workflow command is one identical call in every repo (ganda's audit greps
// for it) and the repo's additions are data a human or an audit reads without
// parsing C#. RepoConfig is already what every dev CLI loads.
//
// Entry syntax, both lists: a repo-relative path. "dir", "dir/", and "dir/**"
// mean the directory tree; any other entry is one exact path ("readme.md" is
// the root readme only). No other wildcards: an entry with '*' or '?' anywhere
// but a trailing "/**" is invalid, and an invalid entry makes the classifier
// build (fail closed) with a message naming the entry.
//
// BuildPaths win over every non-build list. NonBuildPaths never apply to the
// protected build roots (source, tests, tools, msbuild), .github/workflows, .github/actions, or
// a file named .editorconfig: the classifier checks those first.
#endregion

namespace DevCli;

internal sealed class PullRequestBuildConfig
{
  public IReadOnlyList<string>? BuildPaths { get; init; }

  public IReadOnlyList<string>? NonBuildPaths { get; init; }
}
