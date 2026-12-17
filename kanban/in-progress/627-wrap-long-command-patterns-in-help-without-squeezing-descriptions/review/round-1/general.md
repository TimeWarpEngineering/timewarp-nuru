# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/627-wrap-long-command-patterns-in-help-without` vs `master` — `help-command-table-columns.cs`, `help-emitter.cs`, `route-help-emitter.cs`, `help-12-long-command-pattern-wrap.cs`, against `task.md` and the goal restatement in `work.md`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Root command lists, the REPL list, and group `--help` lists now share one column policy. The Command column is a TimeWarp.Terminal key column with word wrap. The Description column is a growing text column whose floor is `min(natural, max(readable, WindowWidth / 3))`, with `readable` clamped to 20–30. That matches the task: short commands keep their natural width while the row fits, a pattern wider than the space left wraps instead of truncating, and the description keeps its header and ordinary words when the terminal is wide enough.

The Flexbox behavior this relies on is in TimeWarp.Terminal 2.0.0-beta.8 (the package this repo references). On the fit pass a key column does not shrink. On the hold-floors pass the description stays at its floor and the command column narrows, which is what makes word wrap run. The drop-floors pass takes the description below that floor only when the floors themselves do not fit. For the fixture (description 71 cells, longest word 8, longest option token 30), the floor is 20, 26, and 63 at widths 60, 80, and 190, and the command column stays wider than that 30-cell token. The new test rebuilds the pattern and the description from wrapped cells at those three widths for group help and root help. Task 616's `help-02` file is unchanged. The goal restatement matches the task; the REPL list is the same policy inside `help-emitter.cs`, which the task says to check. Recorded `## Results` cover the build, the new tests, task 616, group help, per-command help, the REPL catalog, and a clean audit. Gates were not re-run.

## Issues

<!-- None. -->
