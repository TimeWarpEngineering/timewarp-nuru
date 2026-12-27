# Configuration file location (`dev.jsonc`)

Part of [TimeWarp.Nuru.DevCli](readme.md).

The repo's DevCli configuration is one `dev.jsonc` file. `DevCliConfigLocator` picks it, and
`RepoConfigService` and `PullRequestBuildClassifier` both use that one rule (kanban tasks 630-002
and 632):

1. **Explicit values.** A command option still wins over the file (`check-version --package`,
   `workflow --attestation`), and a caller that passes its own `PullRequestBuildConfig` to
   `PullRequestBuildClassifier.DecideAsync(repoRoot, eventName, eventPath, config)` reads no file.
   There is no option that names a different file.
2. **`.tools/timewarp/dev-cli/dev.jsonc`**, the vendor path: TimeWarp's namespace in the shared
   `.tools` layout.
3. **No file.** Readers use defaults (an empty `RepoConfig`).

The repo root is found by walking up from the current directory (or the path the classifier is
given) to the first directory with a `.git` directory or a `.git` file. A linked worktree reads
its own files, never the main worktree's, and a command run in a subdirectory reads the root's
file.

**Errors.** `RepoConfigService` throws on malformed JSON. The classifier requests a full build
and names the file in its message.

**Migration.** Move the repository's configuration to `.tools/timewarp/dev-cli/dev.jsonc`
when upgrading. DevCli ignores files in the former pilot and legacy locations.
