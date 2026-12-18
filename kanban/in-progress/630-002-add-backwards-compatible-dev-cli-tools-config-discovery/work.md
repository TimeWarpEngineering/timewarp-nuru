# Work: 630-002 Add backwards-compatible DevCli .tools config discovery

## Goal (implementer restatement)

Implement native discovery of `.tools/devcli/dev.jsonc` in Nuru DevCli while preserving `.timewarp/dev.jsonc` as a legacy fallback.

- Use a single discovery rule for RepoConfigService and PullRequestBuildClassifier.
- Preserve explicit overrides where supported, select the tool-owned file before the legacy file, and otherwise use existing defaults.
- Diagnose differing files when both exist without combining them.
- Preserve existing parse and error semantics.
- Resolve the current repository or linked Git worktree root from nested invocation paths, including when `.git` is a file.
- Verify classifier behavior for each configuration path and for a change that moves the config.
- Cover new only, legacy only, both present, absent, nested directory, and linked worktree cases in focused tests.
- Document precedence, conflict behavior, and the staged migration.
- Identify the shipped DevCli version the pilot can consume.

## Results

DevCli now reads its configuration from `.tools/devcli/dev.jsonc` and falls back to the legacy `.timewarp/dev.jsonc`. A new `DevCliConfigLocator` is the one discovery rule that `RepoConfigService` and `PullRequestBuildClassifier` share. Precedence: explicit values first (command options, or a `PullRequestBuildConfig` passed to the explicit `DecideAsync` overload; no file-path override existed before and none is added), then `.tools/devcli/dev.jsonc`, then `.timewarp/dev.jsonc`, then the existing defaults. When both files exist and differ byte for byte, the `.tools` file is used, nothing is merged, and DevCli warns with both paths: on stderr from `RepoConfigService`, which now takes an `ITerminal`, or at the end of the classifier's decision message. Identical copies are the staged-migration state and produce no warning. The root comes from `Git.FindRoot`, which accepts a `.git` directory or a `.git` file, so a nested directory and a linked worktree each resolve their own root. The classifier's `DecideAsync(repoRoot, ct)` now resolves the root from any path inside the repo. `DecideFromRepositoryAsync(startPath, eventName, eventPath, ct)` is the same call with the event inputs passed in. Only the selected file is parsed, and errors behave as before: `RepoConfigService` throws on malformed JSON, and the classifier builds with a message naming the selected file. A pull request that adds, edits or moves either config file builds. The precedence, the conflict behavior, the staged migration and rollback are documented in the new `source/timewarp-nuru-devcli/dev-config.md`, linked from the readme's Configuration section, with a migration note and a changelog entry.

**DevCli version for the pilot (630-003):** this ships in the first DevCli release after `4.0.0-beta.24`. `source/Directory.Build.props` is `4.0.0-beta.24`, which is already tagged, and this change is the first product change since that tag. So the pilot consumes **TimeWarp.Nuru.DevCli 4.0.0-beta.25** once that release is cut. Version bumps and releases belong to release tasks (628 bumped beta.24), so this PR does not bump the version.

Operator messages no longer name `.timewarp/dev.jsonc` as the only config file. The `checkVersionConfig.feeds` errors, the `dev release` no-packages error, the `dev workflow --attestation` help text and the attestation `warn` advisory now say `dev.jsonc`, so an operator whose config lives in `.tools/devcli/dev.jsonc` is not sent to the ignored legacy file. `documentation/developer/guides/releasing.md` says `dev.jsonc` in those places and defines it once in the Overview as the discovered file, with a link to `dev-config.md`.

**Fix pass 1 (review round 1):** M1 fixed (the four operator strings above, plus Design and Purpose comments in `check-version-command.cs`, `check-version-config.cs`, `attestation-config.cs` and `release-attestation-guard.cs`; `check-version-09b-declared-feed-lookup.cs` now asserts the unknown and empty feeds errors do not contain `.timewarp/dev.jsonc`). M2 fixed (`releasing.md` lines for publish-state packages, `dev release` attestation mode, promotion-pipeline attestation mode and `checkVersionConfig.feeds`). See `review/round-1/merged.md`.

**Review disposition:** clean after round 2 (effort 1, roster general). Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0 open / 1 fixed / 0 wontfix; nit 0. M1 and M2 are fixed. No new findings. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-09b-declared-feed-lookup.cs` (feeds errors say `dev.jsonc`, not `.timewarp/dev.jsonc`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-01-discovery.cs`
- In a scratch repo, copy `.timewarp/dev.jsonc` to `.tools/devcli/dev.jsonc` and change one value. `dev check-version` then warns on stderr that the two files differ and that it uses `.tools/devcli/dev.jsonc`.

Expect:
- New only, legacy only, identical copies, differing copies (tools wins, no merge, warning), absent (defaults), a nested start directory, and a linked worktree (its own root, not the main worktree's) all resolve as described. A malformed selected file keeps its parse error.
- The classifier reads `pullRequestBuild` from either path, from a nested directory and inside a linked worktree. With differing copies the message ends with the warning. A malformed selected file builds and names that file. A PR that moves `.timewarp/dev.jsonc` to `.tools/devcli/dev.jsonc` builds.

Gates (run on this tree):
- `./bin/dev build`: passed, 0 errors (log `/tmp/630-002-build.log`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-01-discovery.cs`: PASS, 14/14. The first run failed TWA0023 (property `Source` renamed to `SelectedDevCliConfigSource`) and passed after the fix.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs`: PASS.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-04-endpoint-zero-package.cs`: PASS (edited: passes the terminal to `RepoConfigService`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs`: PASS (edited: same).
- `./bin/dev self-install`: succeeded. `tools/dev-cli` compiles the changed content, including `RepoConfigService(ITerminal)` through DI.
- `ganda repo audit --fix`: 46 passed, 0 failed. The first run failed `source-file-line-cap` (DevCli `readme.md` at 510 lines). The new section moved to `source/timewarp-nuru-devcli/dev-config.md`, and the rerun is clean.
- Fix pass 1 gates (run on the fix tree):
  - `./bin/dev build`: passed (log `/tmp/630-002-fix2-build.log`).
  - `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-09b-declared-feed-lookup.cs`: PASS, 10/10.
  - `./bin/dev self-install`: succeeded (`tools/dev-cli/endpoints/workflow-command*.cs` changed).
  - `ganda repo audit --fix`: 46 passed, 0 failed, 0 warnings; no fixes applied.
- `dev-cli-config-01-discovery.cs` is multi-mode safe (no environment or current-directory changes) and is also compiled into the CI `JARIBU_MULTI` assembly. CI runs it there.

## Notes

- Flow 265 (the shared contract) and Ganda 878 are still to-do. Both name the same order this implements: explicit, then new, then legacy, then defaults, and diagnose without merging. Ganda's own DevCli readers still read only `.timewarp/dev.jsonc` until 878 lands. That is why the staged migration keeps identical copies.
- Breaking for direct construction only: `new RepoConfigService()` now needs an `ITerminal`. DI registrations (`AddSingleton<IRepoConfigService, RepoConfigService>()`) are unchanged. A search of the org's master worktrees found direct construction only in Nuru's own tests, which this change updates.
- The explicit-config classifier message for an invalid entry now reads `dev.jsonc pullRequestBuild entry ...`, because that overload does not know which file the config came from.

## Review

Round 1, effort 3, roster general, opened M1 (bug) and M2 (suggestion). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

Round 2, effort 1, roster general, reviewed the fix delta (`f5c834bd`), not the whole branch. M1 and M2 are fixed. No new findings. Disposition: clean. Paths: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

The implementer restatement matches the task checklist. Flow 265 and Ganda 878 are still to-do and name the same order this change implements. No misread.
- Round 1: Blocked — open M1, M2
- Round 2: Done
## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e23def0c-8e92-448c-acac-c591dd8015b0, max-turns 500, Done — 2026-12-18T01:09:39Z
- Review oracle: grok, session 01a286b3-3e99-7490-93dc-4d3dd1315b9e, effort 3, roster general, round 1, open findings M1 M2 — 2026-12-18
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a286b3-3e99-7490-93dc-4d3dd1315b9e, max-turns 200, artifacts general.md, merged.md — 2026-12-18T01:19:31Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ae4de8db-d881-47a1-80da-686ea6f8fda1, max-turns 500, Done — 2026-12-18T01:24:43Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7), effort 1, roster general, round 2, disposition clean, artifacts general.md, merged.md, disposition.md — 2026-12-18
