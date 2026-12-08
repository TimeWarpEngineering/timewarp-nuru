# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** the delta since round 1: commit `b01606fe` (two comment lines in two test files, plus the card) and the card-only commit `22a025c0`.

## Summary

The fix pass rewrote the two Purpose-region sentences that round 1 reported as M1. Neither sentence now has `before`, `since`, `until`, `from` or `as of` followed by a task number or a date, and no suppression was added. The card records the fix-pass build and a standalone run of both files, and the Decisions section now names the keyword form. M1 is fixed. No new finding.

## Prior findings

### M1 — Severity: bug — Status: fixed
- File: tests/timewarp-nuru-tests/generator/generator-37-incrementality-caching.cs:19 and tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs:8
- What changed:
  - generator-37 line 19: `Before 454-010 these reported Modified/New on every edit` became `These steps used to report Modified/New on every edit`.
  - generator-76 line 8: `Before 584 the generator never read ConstraintAlias` became `The generator used to ignore ConstraintAlias`.
- Checked by reading both regions in full. The task numbers that remain (`kanban 454-010` on line 7 and `Task 482-008` on line 23 of generator-37, `Kanban 584:` on line 7 of generator-76) are not in parentheses and do not follow one of the five keywords, so the rule does not match them.
- The product delta is those two lines. It has no `#pragma`, no `<NoWarn>` and no `.editorconfig` change. `.editorconfig` still has no TWA0054 line; the TWA0023 and TWA0053 lines stay for tasks 619 to 625.
- Checked with one targeted command, not a build or a test run: `python3 -I /tmp/review610/scan.py`, the same line scan round 1 used (every tracked `.cs` file, both forms, inside the three regions). Reason: confirm the fix removed both hits and added none. It reports 0 hits in 1,201 files.
- Recorded gates cover the delta: under `Gates run`, the fix pass lists `./bin/dev build` passed with 0 errors, generator-37 passed 3/3 and generator-76 passed 5/5, each compiled standalone with analyzers on. The reviewer did not compile either file.
- The Decisions sentence now says the first scan covered the parenthesised form, that round 1 found two more in the keyword form, and that all nine are fixed.

## Issues

None.

## Notes

- The branch is 15 commits behind `master`. Those commits change no `.cs` file (`git diff --name-only <merge-base> master -- '*.cs'` lists none), so `master` adds no new region comment for the rule to report after the merge.
- The misread is already under `## Learnings` on the card (the restatement's gate was `./bin/dev build` only, and it did not name the keyword form). Nothing to add in this round.
