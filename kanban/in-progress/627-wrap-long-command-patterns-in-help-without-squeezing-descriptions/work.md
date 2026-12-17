# Task 627 work log

## Goal (implementer restatement)

Generated help command tables (root `--help` command lists, the REPL list, and `group --help`
lists) declare the Command column with `AddKeyColumn`, which never shrinks. When one pattern is
nearly as wide as the terminal, the Description column is pushed to its 2-cell floor: the header
becomes `D…` and every word breaks. Fix the column policy in the Nuru analyzer emitters
(`help-emitter.cs` and `route-help-emitter.cs`) so that:

- Root and group command lists use one shared sizing policy. Short commands keep their natural
  width; the Description column takes the spare width.
- A Command cell wider than the space left wraps onto continuation lines instead of being
  truncated, so the trailing options are still printed.
- The Description column has a minimum width large enough for its header and ordinary words, so it
  stays readable whenever the terminal is wide enough; the TimeWarp.Terminal Flexbox pass only
  takes it below that floor when the floors themselves do not fit.

Acceptance:

- New regression tests in `tests/timewarp-nuru-tests/help/` at 60, 80 and 190 columns, each with a
  pattern longer than the terminal, a short sibling command and a multiword description. They check
  the last option is present, the description words are whole, and no line is wider than the
  terminal.
- Task 616 tests in `help-02-table-formatting.cs` still pass unchanged.

## Results

Generated help command tables no longer let a long command pattern squeeze the Description
column to a sliver. Root command lists, the REPL list, and group-level `--help` lists now share one
column policy in the new `HelpCommandTableColumns` emitter helper: the Command column is a
TimeWarp.Terminal key column with word wrap, so short commands keep their natural width and a
pattern wider than the space left wraps at spaces onto continuation lines with every trailing
option still printed. The Description column grows into spare width and gets a Flexbox floor of
`min(natural, max(readable, WindowWidth / 3))`: `natural` is the widest description (or the header),
`readable` is the longest description word clamped to 20–30 cells, and a third of the window gives
long descriptions a fair share of a wide terminal. The header and ordinary words stay whole whenever
the terminal is wide enough; TimeWarp.Terminal only takes Description below that floor when the
floors themselves do not fit. Task 616 coverage is unchanged and passes.

### How to validate

Smoke: `./bin/dev test tests/timewarp-nuru-tests/help/help-12-long-command-pattern-wrap.cs`
Expect: 6 tests pass. Group help (`task --help`) and root `--help` at 60, 80 and 190 columns each
rebuild the full long pattern (ending in `--final-trailing-option`) from the wrapped Command
cells, rebuild the multiword description word for word, keep the `Description` header whole, keep
the short sibling `list` and its description on one line, print no `…`, and print no line wider
than the terminal.

Gates (this tree):

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `./bin/dev test tests/timewarp-nuru-tests/help/help-12-long-command-pattern-wrap.cs` — PASS (6/6, new file).
- `./bin/dev test tests/timewarp-nuru-tests/help/help-02-table-formatting.cs` — PASS (task 616 coverage).
- `./bin/dev test tests/timewarp-nuru-tests/help/help-04-group-level-help.cs` — PASS (group help).
- `./bin/dev test tests/timewarp-nuru-tests/help/help-10-configure-help-filtering.cs` — PASS (per-command `--help` rows, REPL list).
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs` — PASS (REPL commands in CLI help).
- `ganda repo audit --fix` — clean, 46 passed, 0 failed. The first run marked the new test file executable (committed) and flagged a `#pragma warning disable RCS1163` copied from a neighbour test (removed; the handler now uses its parameters, and the file was rerun: PASS 6/6) plus the flat kitchens that `origin/master` 9263763b already folderized (merged `origin/master`; only kanban renames came in).

### Review

Round 1, effort 2, roster general. Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: **clean**. No misread between the goal restatement and `task.md`. Gates were not re-run; the record above covers the change.

Paths:

- `review/review-framework.md`
- `review/round-1/general.md`
- `review/round-1/merged.md`
- `review/disposition.md`

## Review

- Round 1: Done

## Notes

- Root help prints a grouped route's raw route pattern (`--flag?`), while group help prints the
  display pattern (`[--flag]`). That difference predates this task; the new test asserts each as it
  is today.
- The generator reads `WithDescription` arguments only as string literals; a `const` reference
  produces an empty description. The new test repeats the literals for that reason.

## Refactor proposal

Root help could use `HelpPatternHelper.BuildPatternDisplay` for grouped rows so root and group
lists show the same pattern form. Out of scope here (it changes visible help text).

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e243ec3b-22e3-4331-afc0-d38bf04b4e8d, max-turns 500, Done — 2026-12-17T04:55:23Z
- Review oracle: general reviewer (grok), effort 2, roster general, round 1, disposition clean — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2825b-b1a2-7fa3-b483-a5a03f4eb55b, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-17T05:03:46Z
