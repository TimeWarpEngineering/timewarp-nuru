## Goal (implementer restatement)

Cap Nuru CodeStyle at selected SDK Roslyn
- Confirm the selected SDK/Roslyn and existing package references; document why CodeStyle needs the ceiling.
- Test Microsoft.CodeAnalysis.Analyzers 5.13.0 independently with CodeStyle at 5.12.0; cap Analyzers only if the compatibility failure is reproduced.
- Add the exact CodeStyle ceiling beside the existing CSharp ceiling, preserving other settings and adding the task 641 reason comment.
- Verify audit, outdated/deferred version selection, and one-repo wave dry-run against the changed config; use an isolated checkout if Ganda resolves a linked worktree to origin-home.
- Build and run relevant tests under SDK 11.0.101, record the Analyzer trial, and preserve audit --fix changes.
- Commit and publish only this task's result; do not launch a wave or release packages.

## Session

2026-12-23 · Task 641 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T05:11:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 33c55804-438d-4ee5-a4df-9da9f62baaae, max-turns 80, artifacts verdict.json — 2026-12-23T05:12:58Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T05:15:17Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes
- Fix pass 2 addressed M1 by correcting the pin comment in Directory.Packages.props. Only Microsoft.CodeAnalysis.Analyzers may move independently.

- `dotnet --version` selected 11.0.101. Its `Roslyn/bincore/csc.dll -version` reported 5.12.0-1.26569.104. Directory.Build.props references CodeStyle privately. Its 5.13.0 analyzers can trigger CS9057 when loaded by this older compiler.
- For the controlled trial I changed only Microsoft.CodeAnalysis.Analyzers in Directory.Packages.props from 5.12.0 to 5.13.0. The Nuru analyzer project's project.assets.json confirmed Analyzers 5.13.0 and CodeStyle 5.12.0. `./bin/dev build` passed without CS9057. I restored the trial pin before the gates.
- The first wave preview resolved the original home policy. I isolated both GANDA_HOME and REPOSET_HOME and used a local clone of the task head with the edited .editorconfig in the configured worktrees root. Only dry runs were performed. No wave or release launched.

## Results

Nuru now limits Microsoft.CodeAnalysis.CSharp.CodeStyle to the selected SDK's Roslyn version alongside Microsoft.CodeAnalysis.CSharp. This keeps 5.12.0 eligible on SDK 11.0.101 and defers 5.13.0 to prevent CS9057. Microsoft.CodeAnalysis.Analyzers remains uncapped because its independent 5.13.0 build passed.

### How to validate

- Smoke with `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --dry-run` in the isolated clone. Passed. Expect CSharp and CodeStyle to select 5.12.0 and defer 5.13.0.
- Run `ganda task wave --reposet nuru --package 'Microsoft.CodeAnalysis.*' --dry-run --verbose` against that single clone. Passed. Expect only the dev-only Analyzers 5.12.0 to 5.13.0 update and zero releases.
- `./bin/dev build` passed on SDK 11.0.101 with the original package pins.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs` passed all six cases.
- `ganda repo audit --fix` passed with 44 checks, zero failures and no edits. One task-live-dead-end warning reported a store read failure for one live task.
- Fix pass 2 compared the parsed XML against HEAD with Python ElementTree. All elements and versions matched. The comment-only fix touched no tests and M1 named none, so the build and tests above were not repeated.
- Fix pass 2 ran `ganda repo audit --fix`. All 44 checks passed with no edits and the same store read warning.

### Review disposition

- Disposition: `clean`, after two rounds at effort 1 with the `general` reviewer.
- Final counts: 0 open, 1 fixed, 0 wontfix. M1 (suggestion) is fixed: the pin comment in Directory.Packages.props now agrees with the CodeStyle ceiling.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.
