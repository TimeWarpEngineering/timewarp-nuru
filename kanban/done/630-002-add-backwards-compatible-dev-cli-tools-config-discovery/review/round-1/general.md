# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch `task/630-002-add-backwards-compatible-dev-cli-tools-config` vs `master` (merge-base `3e4750b5`). `DevCliConfigLocator`, `RepoConfigService`, `PullRequestBuildClassifier`, discovery tests, DevCli readme / `dev-config.md` / migration notes, and the callers those readers reach (check-version, release, workflow). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`DevCliConfigLocator` is the one discovery rule both readers use: explicit values, then `.tools/devcli/dev.jsonc`, then `.timewarp/dev.jsonc`, then defaults. Differing copies warn and do not merge. `Git.FindRoot` resolves a nested directory and a linked worktree (`.git` file or directory). The new tests cover the checklist cases, and the recorded build, focused tests, self-install, and audit cover the change. The gap is copy that still tells the operator the file is only `.timewarp/dev.jsonc` after the selected file can be the tools path.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-nuru-devcli/content/any/services/check-version-config.cs:66
- Description: Violation. Feed and package errors still name `.timewarp/dev.jsonc` as the file that was read. Trigger: a tools-only `.tools/devcli/dev.jsonc` whose `checkVersionConfig.feeds` is empty or unknown (the same for a differing pair where the tools file holds the bad value and the legacy file does not). `PackageFeedsResolver.Resolve` returns `checkVersionConfig.feeds in .timewarp/dev.jsonc ...` (`check-version-config.cs:66` and `:90`). `release-command.guards.cs:122` tells the operator to set `checkVersionConfig.packages` in `.timewarp/dev.jsonc`. `workflow-command.cs:71` and `workflow-command.verification.cs:164` say the attestation mode lives in that same legacy path. Impact: the operator edits or creates the legacy file. When the tools file exists, that edit is ignored, so the gate keeps failing on the file DevCli actually parsed. The locator's own conflict warning and the classifier's unreadable-file message already name the selected file; these strings do not. `check-version-command.cs:133` already avoids a hardcoded directory (`Use --package or checkVersionConfig.packages.`).
- Suggestion: Stop naming `.timewarp/dev.jsonc` as the only config file in those four strings. Say `dev.jsonc`, or the selected relative path from `DevCliConfigLocation`. Match the check-version command's path-free wording where the resolver does not know which file was opened. Update the Design sentence at `check-version-command.cs:13` so it no longer states the override comes from `.timewarp/dev.jsonc` only. Recurrence: extend `check-version-09b-declared-feed-lookup.cs` so an unknown or empty feeds error does not contain `.timewarp/dev.jsonc`.
- Status: open

### Issue 2 — Severity: suggestion
- File: documentation/developer/guides/releasing.md:68
- Description: Opportunity. Documentation drift. The release guide still describes current behavior as reading only `.timewarp/dev.jsonc`: the publish-state package set (`releasing.md:68`), attestation mode on `dev release` (`:113`), attestation mode on the promotion pipeline (`:181`), and `checkVersionConfig.feeds` (`:293`). The locator Design region and `dev-config.md` say the selected file is `.tools/devcli/dev.jsonc` when that file exists. Impact: an operator following the guide edits the legacy file after the pilot moves config, and DevCli keeps reading the tools file.
- Suggestion: Point those current-behavior sentences at the discovery rule in `source/timewarp-nuru-devcli/dev-config.md` (tools path, else legacy). Leave historical migration-note sentences that describe older releases as they are.
- Status: open
