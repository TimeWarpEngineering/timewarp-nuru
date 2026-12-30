## Session

- Task 732, implementer-codex, uncapped, wave 20261230T180851Z-555488.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T18:38:38Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3e9d1372-633c-4a14-9c7d-270b057c537b, max-turns 80, artifacts verdict.json — 2026-12-30T18:40:19Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T18:44:35Z

## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-nuru. Move each pin to the released version.

- TimeWarp.Amuru 3.0.0-beta.22 -> 3.0.0-beta.23 (library reference in source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj).
- TimeWarp.Amuru.Tools 3.0.0-beta.22 -> 3.0.0-beta.23 (library reference in source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj).
- Set <Version> in source/Directory.Build.props from 4.0.0-beta.35 to 4.0.0-beta.36 in this pull request. The wave releases it after merge.

### Round 1 fixes

- M1 — Recapture the task 570 proof on TimeWarp.Nuru 4.0.0-beta.35 and record the counts and output changes.
- M2 — Correct the minimum Amuru versions in the migration notes and changelog.
- M3 — Record the Jaribu and proof pin changes and their source.

## Results

Updated the central pins for TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.23 and advanced Nuru to 4.0.0-beta.36 for the release wave. The DevCli migration notes and changelog now match the package's minimum Amuru versions. The original `ganda repo audit --fix` report confirms that `package-pin-currency` bumped TimeWarp.Jaribu from 1.0.0-beta.29 to 1.0.0-beta.31 and the TimeWarp.Nuru proof pin from 4.0.0-beta.33 to 4.0.0-beta.35. Recapturing the task 570 proof on beta.35 produced identical output.

Review disposition: clean after 2 rounds (effort 1, `general`). M1 (bug), M2 (suggestion) and M3 (nit) are fixed; 0 open, 0 wontfix. Files are under `review/`: `review-framework.md`, `round-1/` and `round-2/`.

### How to validate

- Smoke — run `./bin/dev build` (passed on both the initial and fix passes), then inspect the manifest with `unzip -p artifacts/packages/TimeWarp.Nuru.DevCli.4.0.0-beta.36.nupkg '*.nuspec'`.
- Expect — package version 4.0.0-beta.36 and both Amuru dependencies at 3.0.0-beta.23 (verified).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-06-props-version-reader.cs` passed all 8 cases.
- `kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh` ran `calc.cs` against the published beta.35 package and printed `8 PASS` and `0 FAIL`. All files under `capture/` were byte-for-byte unchanged.
- `ganda repo audit --fix` passed on both passes with 48 checks passed, 0 failures and 5 warnings (build-settings, gitignore-scope, task-live-dead-end, workflow-settings, written-paths). The store read failed for one live task.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
