# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general (two passes: reviewer-grok, then reviewer-claude)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tests/timewarp-nuru-tests/generator/generator-37-incrementality-caching.cs:19
- Description: Two Purpose-region comments still raise TWA0054, and both files are compiled by the CI standalone phase, so CI fails once this branch turns the rule on.
  - `tests/timewarp-nuru-tests/generator/generator-37-incrementality-caching.cs:19` says `Before 454-010`.
  - `tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs:8` says `Before 584`.

  The rule at the pinned version (`comment-dating.cs`, tag `v1.0.0-beta.21` of timewarp-source-generators) matches two forms inside a Purpose, Design or Open Questions region: an id or a `YYYY-MM-DD` date in parentheses, and the words `since`, `until`, `before`, `from` or `as of` followed by an id or a date. An id is three or more digits, with an optional hyphen and three more. The card's scan looked for the parenthesised form only.

  Both files are on the standalone list (`tests/ci-standalone/run-standalone-tests.cs:68` and `:98`). A standalone test file gets the `TimeWarp.SourceGenerators` analyzer from the root `Directory.Build.props` and `TreatWarningsAsErrors=true` from `tests/Directory.Build.props`, and it sits under `RepositoryRoot`, so the analyzer treats it as owned. The card's own record shows analyzers failing a standalone run (`repl-40` on IDE1006). `./bin/dev build` cannot see these comments, because the solution does not include test files and the multi-mode assembly sets `RunAnalyzersDuringBuild=false`. The recorded `./bin/dev test` runs covered the seven edited files, not these two.

  Checked with one targeted command, not a build or a test run: `python3 /tmp/review610/scan.py`, a line scan of every tracked `.cs` file for both forms inside the three regions. Reason: find out whether any region comment still matches the rule after the parenthesis-only sweep. It reports these two lines and no others on this branch (1,201 files). On `master` it reports the same two plus the 11 sites this branch fixed. Neither file was compiled by the reviewer.
- Suggestion: Rewrite both sentences so the region text has no `before`, `since`, `until`, `from` or `as of` followed by a task id or a date. Say what the generator did wrong and what it does now, without the task number. Do not add a `#pragma`, a `<NoWarn>` or an `.editorconfig` line. Then run `./bin/dev test` on those two files and add both results under `Gates run`. Also correct the Decisions sentence that says the scan covered task numbers in parentheses, so the card records the keyword form.
- Source: general
- Disposition notes:

## Evidence

The prompt listed no screenshots under `evidence/`, and the task folder has no `evidence/` folder. None were viewed. The change has no page or UI.

## Duplicates / conflicts

- Both passes raised the same finding on the same two lines. It is one issue, M1.
- No disposition yet. M1 is open, so `review/disposition.md` is not written in this round.
