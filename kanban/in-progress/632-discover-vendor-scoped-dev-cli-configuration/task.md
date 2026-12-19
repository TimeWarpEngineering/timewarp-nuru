# Discover vendor-scoped DevCli configuration

## Description

Add native discovery of TimeWarp's vendor-scoped DevCli config at `.tools/timewarp/dev-cli/dev.jsonc`. Preserve compatibility with the two earlier paths and coordinate with Flow 270 and Ganda 898.

## Checklist

- [ ] Apply the same discovery rule to RepoConfigService and PullRequestBuildClassifier. Precedence is an explicit override where supported, then `.tools/timewarp/dev-cli/dev.jsonc`, `.tools/devcli/dev.jsonc`, `.timewarp/dev.jsonc`, then the tool's existing defaults. Warn when coexisting files differ, use the highest-precedence candidate, and never merge them. Preserve existing malformed-file behavior.
- [ ] Resolve relative to the current checkout from nested invocation paths, including linked Git worktrees. Cover precedence, identical and conflicting copies, malformed config, absent configuration, checkout isolation, and classifier behavior in tests.
- [ ] Keep the vendor path, pilot path, and legacy path correctly classified for CI and green-key. Verify the eventual move triggers the required checks. Document supported paths, precedence and diagnostics.
- [ ] Record the compatibility evidence for Nuru task 633.

## Notes

Reader support only. Nuru 633 owns the file relocation. Related pilot: Nuru 630-003. No hooks, other directory moves, or release in this task.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-19)
