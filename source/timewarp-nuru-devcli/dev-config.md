# Configuration file location (`dev.jsonc`)

Part of [TimeWarp.Nuru.DevCli](readme.md).

The repo's DevCli configuration is one `dev.jsonc` file. `DevCliConfigLocator` picks it, and
`RepoConfigService` and `PullRequestBuildClassifier` both use that one rule (kanban task 630-002):

1. **Explicit values.** A command option still wins over the file (`check-version --package`,
   `workflow --attestation-mode`), and a caller that passes its own `PullRequestBuildConfig` to
   `PullRequestBuildClassifier.DecideAsync(repoRoot, eventName, eventPath, config)` reads no file.
   There is no option that names a different file.
2. **`.tools/devcli/dev.jsonc`**, the tool-owned location in the shared `.tools` layout.
3. **`.timewarp/dev.jsonc`**, the legacy location.
4. **No file:** the existing defaults (an empty `RepoConfig`).

The repo root is found by walking up from the current directory (or the path the classifier is
given) to the first directory with a `.git` directory or a `.git` file. A linked worktree reads
its own files, never the main worktree's, and a command run in a subdirectory reads the root's
file.

**Both files present.** The `.tools` file is used and the legacy file is ignored. Values are
never merged. When the two files differ byte for byte, DevCli warns on stderr
(`RepoConfigService`) or at the end of the decision message (`PullRequestBuildClassifier`) with
both paths and the file it used. Identical copies are not reported.

**Errors.** Only the selected file is parsed, with the same behavior as before:
`RepoConfigService` throws on malformed JSON, and the classifier builds with a message that names
the selected file.

**Staged migration.** Older DevCli and Ganda versions read only `.timewarp/dev.jsonc`.

1. Upgrade the repo's DevCli pin to a version with this discovery (the first release after
   4.0.0-beta.24).
2. Copy `.timewarp/dev.jsonc` to `.tools/devcli/dev.jsonc` and keep the two identical while any
   consumer (an older DevCli pin, Ganda's DevCli readers) still reads the legacy path.
3. Delete `.timewarp/dev.jsonc` once every consumer reads `.tools/devcli/dev.jsonc`.

To roll back, restore `.timewarp/dev.jsonc` and delete `.tools/devcli/dev.jsonc`. A change that
adds, edits, or moves either file builds: neither `.tools/` nor `.timewarp/` is a non-build path.
