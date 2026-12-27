## Session

- Implementation for task 728 in wave 20261227T201055Z-924303.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T22:58:19Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e98f1179-41b3-42b6-b55e-d0d1d2655244, max-turns 80, artifacts verdict.json — 2026-12-27T23:00:04Z

## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-nuru.

- TimeWarp.Amuru 3.0.0-beta.19 -> 3.0.0-beta.20
- TimeWarp.Amuru.Tools 3.0.0-beta.19 -> 3.0.0-beta.20
- Set `<Version>` in source/Directory.Build.props from 4.0.0-beta.32 to 4.0.0-beta.33 in this pull request.
- The wave releases it after merge.

## Results

Updated the central TimeWarp.Amuru and TimeWarp.Amuru.Tools pins to 3.0.0-beta.20 for the Nuru 4.0.0-beta.33 release wave. Both dependencies flow to DevCli consumers.

### Review

- Round 1 (effort 1, general): 1 suggestion open, 0 bugs, 0 nits. No disposition yet; a fix pass is needed.
- M1: `changelog.md` and the DevCli `migration-notes.md` still state 3.0.0-beta.19 as the minimum Amuru version for this release.

### How to validate

- Build with `./bin/dev build`. Passed with zero warnings and errors.
- Smoke with `unzip -p artifacts/packages/TimeWarp.Nuru.DevCli.4.0.0-beta.33.nupkg '*.nuspec'`.
- Expect package version 4.0.0-beta.33 and both Amuru dependency versions at 3.0.0-beta.20. Confirmed in the generated manifest.
- No standalone test files apply to these version-only changes. CI runs the full suite.
- `ganda repo audit --fix` passed with 48 checks passed and zero failures. Warnings covered one unjudged live task due to a store read failure and 32 unmatched written paths.

## Review

- Round 1: Blocked — open M1
