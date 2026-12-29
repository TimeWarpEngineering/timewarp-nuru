## Session

- Codex implementer for task 731, wave 20261229T104721Z-cc758c.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T12:21:49Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 101d5ed2-b270-4e28-9608-011b75b0a82a, max-turns 80, artifacts verdict.json — 2026-12-29T12:23:22Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T12:27:49Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T12:37:50Z

## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-nuru. Move each pin to the released version.

- TimeWarp.Amuru 3.0.0-beta.20 -> 3.0.0-beta.22
- TimeWarp.Amuru.Tools 3.0.0-beta.20 -> 3.0.0-beta.22
- Set <Version> in source/Directory.Build.props from 4.0.0-beta.34 to 4.0.0-beta.35 in this pull request. The wave releases it after merge.

## Results

Updated the central pins for TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.22 and bumped Nuru to 4.0.0-beta.35 for the release wave. The DevCli migration notes and changelog now match the package minimums. The repository audit (`ganda repo audit --fix`) also raised Jaribu from 1.0.0-beta.27 to 1.0.0-beta.29 and the task 570 Nuru proof pin from 4.0.0-beta.31 to 4.0.0-beta.33. It added 17 Process bans to `BannedSymbols.txt`, corrected the `_Imports.razor` pattern, removed four style options and the TWA002 setting from `.editorconfig`, and removed the matching suppression baseline entry. The standalone CI runner now uses Jaribu’s RunfileCoverage.TryRelaunchAsync to preserve coverage and return the child exit code after beta.29 removed the allowEmpty argument from RunAllTests.

### How to validate

- Build with `./bin/dev build` (passed on the CI fix with zero warnings and errors).
- Smoke with `JARIBU_COVERAGE=1 ./bin/dev test tests/ci-standalone/run-standalone-tests.cs`. Expect the custom CI driver (no JARIBU_MULTI guard) to relaunch once and produce Cobertura output. Passed all 63 files and 22 Linux PTY checks with zero failures.
- Smoke with `kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh` (8 PASS, 0 FAIL). Expect all eight checks to pass. Beta.33 reports `literalWords: ["add"]` in capabilities and sizes the root help column to the command name, reducing padding in both plain and ANSI output. Per-route help and JSON argument results stayed unchanged.
- Smoke with `unzip -p artifacts/packages/TimeWarp.Nuru.DevCli.4.0.0-beta.35.nupkg '*.nuspec'` (passed).
- Expect version 4.0.0-beta.35 and both Amuru dependencies at 3.0.0-beta.22 and Terminal at 2.0.0-beta.11.
- `ganda repo audit --fix` passed with 48 checks, zero failures and five warnings (build settings, gitignore scope, task store lookup, workflow settings and unmatched paths).

### Review disposition

- Accepted exceptions after 3 rounds (effort 1, `general` reviewer): 0 open, 3 fixed (1 bug, 1 suggestion, 1 nit), 1 wontfix (nit).
- M1: the task 570 proof was recaptured on beta.33. M2: the documented Amuru minimums match the package. M3: Results lists the audit changes.
- M4 (wontfix, decided by the reviewer): `source/timewarp-nuru-devcli/dev-test.md:94` still says `allowEmpty`, which Jaribu beta.29 names `TestRunOptions.AllowEmpty`. The sentence is still correct about the behavior, so it does not hold the release. Correct the name in the next edit of that file.
- Round 3 covered the standalone runner fix for CI run 52520772073. In the same run `test-multi` failed because the compiler ran out of memory on `twe-runner-03` (7.7 GiB). The three earlier `test-multi` runs checked passed on a runner with 62 GiB. The multi-mode suite has no passing run on Jaribu beta.29 yet; the next CI run must supply it.
- Findings are under `review/round-1/`, `review/round-2/` and `review/round-3/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
