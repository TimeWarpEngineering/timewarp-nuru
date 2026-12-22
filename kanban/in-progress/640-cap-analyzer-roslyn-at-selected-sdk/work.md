## Session

- Filed from Jenzi on 2026-12-22 after inspecting Nuru's Roslyn analyzer project, package pins, SDK selection, and current outdated candidates.
- Scope is the exact `Microsoft.CodeAnalysis.CSharp` pin; other analyzer packages keep their existing independent version policies.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-22T13:56:50Z

## Goal (implementer restatement)

Cap analyzer Roslyn at selected SDK.
- Confirm the CSharp analyzer-host coupling and record the exact package IDs in scope.
- Add `Microsoft.CodeAnalysis.CSharp=sdk-roslyn` to the root `[ganda.audit]` section.
- Verify audit/outdated selection and a no-launch wave dry-run; confirm 5.13 is deferred.
- Run build, CI tests, standalone tests, and audit; record results.
- Commit the `ganda repo audit --fix` baseline (package pins and the source version bump), then rerun build, CI tests, standalone tests, and audit on that tree.
- Make no other pin changes.
- Cut no release and launch no wave.

## Verification notes

- SDK 11.0.101 reports compiler 5.12.0-1.26569.104. `source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj` references `Microsoft.CodeAnalysis.CSharp` and sets `SuppressDependenciesWhenPacking`. The consumer compiler supplies Roslyn.
- Ganda 1.0.0-beta.40 resolved the linked worktree path to origin-home, where the original policy still proposed 5.13.0. To preview the change without modifying origin-home, I used a temporary local clone under bin (identical tracked tree verified with `git diff master HEAD`), copied the edited .editorconfig and pointed an isolated REPOSET_HOME at that single clone. Removed the fixture after the dry runs.
- No pins or release versions changed. No wave or release launched.

## Results

Limit only `Microsoft.CodeAnalysis.CSharp` to the selected SDK's Roslyn version so a package refresh keeps the analyzer loadable by the consumer compiler. Ganda selected 5.12.0 and deferred 5.13.0. The other four CodeAnalysis packages retain their independent update policies.

### How to validate

- Smoke with `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --no-cache --dry-run`. Passed. Expect CSharp 5.12.0 selected and 5.13.0 deferred. Microsoft.CodeAnalysis.NetAnalyzers 11.0.101 and Microsoft.CodeAnalysis.BannedApiAnalyzers 5.6.0 were current.
- In the isolated reposet above, run `ganda task wave --reposet nuru --package Microsoft.CodeAnalysis.CSharp --dry-run --verbose`. Passed. Expect one unchanged repo, selected 5.12.0 and deferred 5.13.0. Repeating with `--package 'Microsoft.CodeAnalysis.*'` proposed only Microsoft.CodeAnalysis.CSharp.CodeStyle and Microsoft.CodeAnalysis.Analyzers from 5.12.0 to 5.13.0, both dev-only.
- `./bin/dev build` passed.
- `./bin/dev workflow --mode pr --stage test-multi` passed (2,482 passed, 7 skipped). Three tests initially lacked zsh. A first retry denied /dev/null access. The successful run used a temporary read-only overlay of the checksum-verified Arch zsh 5.9.2 package with /dev bound via --dev-bind.
- `./bin/dev workflow --mode pr --stage test-standalone` passed (56 files, zero failures).
- `ganda repo audit --fix --verbose` exited 0 after fixes (45 passed, 3 skipped, one task-live-dead-end warning for 604 referencing flat card 077). Package-pin-currency confirmed CSharp 5.12.0 eligible and 5.13.0 deferred.

### Audit scope conflict

The passing audit required TimeWarp.Jaribu 1.0.0-beta.23 → beta.25, TimeWarp.Nuru 4.0.0-beta.27 → beta.28 and the source release version 4.0.0-beta.28 → beta.29. Restored both props files to preserve the explicit task scope. The audit result applies to the auto-fixed tree only. The walk requires committing all audit fixes, so the ceiling cannot be submitted alone until the baseline updates land separately or the task author revises the scope.

## Blocked

2026-12-22: Land the required package-pin and release-version baseline updates separately, or revise task 640 to permit the mandatory audit fixes. Uncommitted claim worktree changes: M .editorconfig
