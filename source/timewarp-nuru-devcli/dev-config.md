# Configuration file location (`dev.jsonc`)

Part of [TimeWarp.Nuru.DevCli](readme.md).

The repo's DevCli configuration is one `dev.jsonc` file. `DevCliConfigLocator` picks it, and
`RepoConfigService` and `PullRequestBuildClassifier` both use that one rule (kanban tasks 630-002
and 632):

1. **Explicit values.** A command option still wins over the file (`check-version --package`,
   `workflow --attestation-mode`), and a caller that passes its own `PullRequestBuildConfig` to
   `PullRequestBuildClassifier.DecideAsync(repoRoot, eventName, eventPath, config)` reads no file.
   There is no option that names a different file.
2. **`.tools/timewarp/dev-cli/dev.jsonc`**, the vendor path: TimeWarp's namespace in the shared
   `.tools` layout.
3. **`.tools/devcli/dev.jsonc`**, the pilot path (first release: 4.0.0-beta.25).
4. **`.timewarp/dev.jsonc`**, the legacy path.
5. **No file:** the existing defaults (an empty `RepoConfig`).

`DevCliConfigLocator.Candidates` lists paths 2 to 4 in that order.

The repo root is found by walking up from the current directory (or the path the classifier is
given) to the first directory with a `.git` directory or a `.git` file. A linked worktree reads
its own files, never the main worktree's, and a command run in a subdirectory reads the root's
file.

**More than one file present.** The first file in the order above is used and the others are
ignored. Values are never merged. Each other file is compared with the used one byte for byte.
Identical copies are not reported. When any copy differs, DevCli warns on stderr
(`RepoConfigService`) or at the end of the decision message (`PullRequestBuildClassifier`). The
warning names the file it used and every file that differs, for example:

```text
Warning: .tools/timewarp/dev-cli/dev.jsonc and .timewarp/dev.jsonc both exist and differ.
Using .tools/timewarp/dev-cli/dev.jsonc; .timewarp/dev.jsonc is ignored and nothing is merged.
Make the files identical while older tools still read .timewarp/dev.jsonc, or delete it.
```

With two differing copies the first sentence reads `A, B and C all exist and differ`. A copy that
cannot be read for the comparison is named with the read error (`A and B both exist and could
not be compared (...)`) and is ignored the same way.

**Errors.** Only the selected file is parsed, with the same behavior as before:
`RepoConfigService` throws on malformed JSON, and the classifier builds with a message that names
the selected file. A malformed vendor file is an error even when a pilot or legacy copy would
parse; DevCli does not fall back to a lower path.

**Staged migration.** A DevCli older than 4.0.0-beta.25 reads only `.timewarp/dev.jsonc`;
4.0.0-beta.25 reads the pilot and legacy paths but not the vendor path. Ganda's DevCli readers
follow their own release (timewarp-ganda task 898).

1. Upgrade the repo's DevCli pin to a version with vendor discovery (the first release after
   4.0.0-beta.25).
2. Copy the current file to `.tools/timewarp/dev-cli/dev.jsonc` and keep the copies identical while
   any consumer (an older DevCli pin, Ganda's DevCli readers) still reads an older path.
3. Delete the older copies once every consumer reads the vendor path.

To roll back, restore the older file and delete `.tools/timewarp/dev-cli/dev.jsonc`. A change that
adds, edits, or moves any of these files builds: neither `.tools/` nor `.timewarp/` is a non-build
path for `PullRequestBuildClassifier`, and timewarp-nuru's green key counts all three paths as code
inputs.
