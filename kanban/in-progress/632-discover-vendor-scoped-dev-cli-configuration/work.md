# Work: 632 Discover vendor-scoped DevCli configuration

## Goal (implementer restatement)

Add native discovery of TimeWarp's vendor-scoped DevCli config at `.tools/timewarp/dev-cli/dev.jsonc`. Preserve compatibility with the two earlier paths and coordinate with Flow 270 and Ganda 898.

- Apply the same discovery rule to RepoConfigService and PullRequestBuildClassifier.
- Precedence is an explicit override where supported, then `.tools/timewarp/dev-cli/dev.jsonc`, `.tools/devcli/dev.jsonc`, `.timewarp/dev.jsonc`, then the tool's existing defaults.
- Warn when coexisting files differ, use the highest-precedence candidate, and never merge them.
- Preserve existing malformed-file behavior.
- Resolve relative to the current checkout from nested invocation paths, including linked Git worktrees.
- Cover precedence, identical and conflicting copies, malformed config, absent configuration, checkout isolation, and classifier behavior in tests.
- Keep the vendor path, pilot path, and legacy path correctly classified for CI and green-key.
- Verify the eventual move triggers the required checks.
- Document supported paths, precedence and diagnostics.
- Record the compatibility evidence for Nuru task 633.
- Reader support only: Nuru 633 owns the file relocation. No hooks, other directory moves, or release in this task.

## Results

DevCli now also reads the vendor-scoped `.tools/timewarp/dev-cli/dev.jsonc`. It comes before the pilot `.tools/devcli/dev.jsonc` and the legacy `.timewarp/dev.jsonc`. `DevCliConfigLocator.Candidates` holds that order, and `RepoConfigService` and `PullRequestBuildClassifier` both go through it, so the two readers cannot disagree. Explicit values still win (command options, or a `PullRequestBuildConfig` passed to the explicit `DecideAsync` overload; there is still no file-path override). When no candidate exists, the readers keep their existing defaults. The first file present is used and the others are never read for configuration, so nothing is merged. Every other present copy is compared byte for byte with the selected one. Identical copies, which is the staged-migration state, stay silent. Each copy that differs is named in one warning (`A and B both exist and differ`, or `A, B and C all exist and differ`), which also names the file in use. `RepoConfigService` writes that warning to stderr, and the classifier appends it to its decision message. Parsing is unchanged. A malformed selected file is still an error (`RepoConfigService` throws; the classifier builds and names that file), even when a lower-precedence copy would parse. Root resolution is unchanged (`Git.FindRoot`, `.git` directory or file), so a nested directory and a linked worktree each read their own checkout. `DevCliConfigSource.Tools` is renamed `Pilot`, beside the new `Vendor`, and `ToolsConfigRelativePath` is renamed `PilotConfigRelativePath`. These are internal content types, and nothing outside this repo's tests named them. `dev-config.md`, the DevCli readme, migration notes, `releasing.md`, and the changelog document the three paths, the precedence, the warning, and the staged migration. No file moves (Nuru 633 owns that), and no hooks or release are part of this change.

**Compatibility evidence for Nuru 633:**
- **DevCli package.** `source/Directory.Build.props` is `4.0.0-beta.25`, and tag `v4.0.0-beta.25` exists. That release ships the 630-002 pilot discovery (pilot, then legacy), not the vendor path. Vendor discovery ships in the first DevCli release after 4.0.0-beta.25, which is expected to be **4.0.0-beta.26**. This task cuts no release.
- **timewarp-nuru's own dev CLI and CI.** `tools/dev-cli/Directory.Build.props` compiles `source/timewarp-nuru-devcli/content/any/services/*.cs` from source, and every CI job runs `dotnet run --file tools/dev-cli/dev.cs`. Once this merges, CI's classify, stage, and green-key jobs read the vendor path with no package bump. A local `./bin/dev` needs `dev self-install` (done here; it compiled clean).
- **Live smoke on this checkout.** A temporary `.tools/timewarp/dev-cli/dev.jsonc` that differed from `.tools/devcli/dev.jsonc` made `./bin/dev check-version` print: `Warning: .tools/timewarp/dev-cli/dev.jsonc and .tools/devcli/dev.jsonc both exist and differ. Using .tools/timewarp/dev-cli/dev.jsonc; .tools/devcli/dev.jsonc is ignored and nothing is merged. ...`. An identical copy printed no warning. check-version then stopped at its usual `4.0.0-beta.25 was already released` gate, as it does on master. The temporary file was removed.
- **CI build decision.** `PullRequestBuildClassifier.RequiresBuild` returns true for `.tools/timewarp/dev-cli/dev.jsonc`, `.tools/timewarp/ganda/audit/line-cap-baseline.json`, and `.tools/timewarp/ganda/audit/suppression-baseline.json`, both with no config and with this repo's real `pullRequestBuild` additions (`skills/**`, `.agent/**`, `.claude/**`). A `git mv` from the pilot path to the vendor path lists both paths and builds. Then the locator selects the vendor file. The push trigger's `paths-ignore` does not list `.tools/**`.
- **Green key.** `GreenKeyManifest.IsCodeInputPath` is true for the three vendor paths (new test `Vendor_scoped_tool_paths_stay_code_inputs`), so the 633 move needs a fresh key and runs the required checks.
- **Ganda (898) and Flow (270).** Ganda's own DevCli readers are outside this repo. Until Ganda 898 ships, 633 keeps identical copies at the older path, which is silent here. `dev-config.md` describes that staged migration.

### How to validate

Smoke:
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-01-discovery.cs tests/timewarp-nuru-tests/devcli/dev-cli-config-02-vendor-path.cs tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`
- In a checkout, run `./bin/dev self-install`, then copy `.tools/devcli/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, change one comment, and run `./bin/dev check-version`. Delete the copy afterwards.

Expect:
- Vendor only, vendor over pilot over legacy (no merge), identical copies on every path (silent), only the differing copy named, a malformed vendor file (parse error, no fallback), absent config (defaults), a linked worktree reading its own vendor file and ignoring the main worktree's, the classifier reading the vendor path from a nested directory with the conflict warning appended, a malformed vendor file building, and the pilot-to-vendor move building. All of these pass. The 630-002 pilot and legacy cases still pass. Green-key counts the vendor paths as code inputs.
- The smoke prints the `both exist and differ` warning naming `.tools/timewarp/dev-cli/dev.jsonc` as the file in use. An identical copy prints no warning.

Gates (run on this tree):
- `./bin/dev build`: passed, 0 errors (log `/tmp/632-build.log`). It passed again on the final tree (`/tmp/632-build2.log`). This build does not compile the DevCli content files; the test runfiles and `dev self-install` do.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-01-discovery.cs`: PASS, 14/14 (edited: `Tools` renamed `Pilot`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-02-vendor-path.cs`: PASS, 10/10 (new). The first run failed to compile on TWA0023 and CA1859 in the locator; the second run failed one assertion (the skip message carries trailing text). Both are fixed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`: PASS, 16/16 (edited). The first run failed TWA0053 on an inline comment, which moved into the Design region.
- `./bin/dev self-install`: succeeded. `tools/dev-cli` compiles the changed content.
- `dev-cli-config-01` and `dev-cli-config-02` are multi-mode safe and are also compiled into the CI `JARIBU_MULTI` assembly. `green-key-01-rules.cs` runs standalone in CI.
- `ganda repo audit --fix`: 45 passed, 0 failed, 1 warning. The warning is `task-live-dead-end`: "1 live task(s) not judged (store read failed)". That is the audit's kanban store read, not this change. `--fix` changed no files.

### Review disposition

Round 1 (2026-12-19), effort 2, roster `general`. Reviewed `41a003654101bb1b577e7a8d2ac1260e2b072acf`. The implementer restatement matches the task. Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: **clean**. No misread. The host writes `review/round-1/` from the review answer. Framework: `kanban/in-progress/632-discover-vendor-scoped-dev-cli-configuration/review/review-framework.md`.

## Review

- Round 1: Done

## Notes

- `./bin/dev build` passed on the first tree while the content had TWA0023 and CA1859 errors, because it does not compile `source/timewarp-nuru-devcli/content`. Only the devcli test runfiles and `dev self-install` compile it. This repo's instructions already record that (`.agent/local/nuru-specific.md`, task 588).
- `.github/workflows/workflow.yml` comments still name `.tools/devcli/dev.jsonc`, the file's current location. Nuru 633 updates them when it moves the file.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f224d66d-865c-43a5-8711-de04c7a187a5, max-turns 500, Done — 2026-12-19T10:35:12Z
- Review oracle: round 1, effort 2, roster general (grok), clean, 0 findings — 2026-12-19
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28ddf-482b-78a0-9ea1-99a13215eb3c, max-turns 120, artifacts verdict.json — 2026-12-19T10:39:47Z
