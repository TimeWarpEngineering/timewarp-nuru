# Round 3 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-nuru-devcli/readme.md:43 and source/timewarp-nuru-devcli/readme.md:172
- Description: The DevCli package readme stated `git diff --name-only base...head` after the code changed to `--no-renames` (round 1).
- Source: general
- Disposition notes: fixed in 3908f498, re-verified in rounds 2 and 3.

### M2 — Severity: suggestion — Status: fixed
- File: kanban/in-progress/605-keep-both-paths-when-list-changed-paths-async-diffs-a-rename/task.md (`### How to validate`)
- Description: The record had no test run that covered the TimeWarp.Terminal 2.0.0-beta.7 bump (round 1).
- Source: general
- Disposition notes: fixed in round 2. The record now also names the fix-pass runs (build, every help file, every mcphost file).

### M3 — Severity: suggestion — Status: fixed
- File: changelog.md:63, documentation/user/features/auto-help.md:256, source/timewarp-nuru-analyzers/generators/emitters/route-help-emitter.cs:307, tests/timewarp-nuru-tests/help/help-08-route-examples.cs:9
- Description: The TimeWarp.Terminal 2.0.0-beta.7 bump changes what `--help` prints: a Description cell that does not fit wraps onto continuation lines and no longer ends in `…`. The PR says so only in the tests and `task.md`. The changelog names the pin and not the help change, so a repo that asserts `…` or a one-line row in help output fails on the next Nuru beta with no changelog line to explain it, as this PR's own CI did. `auto-help.md:256-257` still says "help tables truncate cell text", and the same sentence is in the comments at `route-help-emitter.cs:307` and `help-08-route-examples.cs:9`.
- Suggestion: Add a `### Changed` entry, for example: "**Help**: A description that does not fit the terminal wraps onto continuation lines instead of ending in `…` (TimeWarp.Terminal 2.0.0-beta.7). The first column still keeps its full width. A test that asserted `…` or a single-line row in help output needs the wrapped text (605)." Reword `auto-help.md:256-257` so the reason for full-width examples is true under wrapping (an example command stays on one line, where a table cell would wrap it in a narrow terminal), and make the same change to the two comments.
- Source: general
- Disposition notes: fixed in the implement-fix-2 pass after round 3. `changelog.md` has a `### Changed` **Help** entry; `auto-help.md`, the `route-help-emitter.cs` Examples comment and the `help-08` Purpose region now say an example command stays on one line where a table cell would wrap it. Build green; help-08 8/8.

## Verified without findings

- The four test changes are a deliberate spec change stated in the same PR (the `task.md` fix-pass section and Results, the `help-02` Purpose region, the `mcphost-01b` comment). They are not a weakened check: the tests now assert the whole description, a wrapped row, and no `…`, and keep the first-column and 60-column assertions.
- The row-joining helpers fail closed when the row is missing.
- The three standalone compile fixes (`help-10` RCS1021, `mcphost-01` CA2016, `mcphost-01b` RCS1021) change the code and add no suppression. The generator reads the expression-bodied `ConfigureHelp` lambda and the method-group handler.
- Recorded test counts match the files (help-02 13, help-10 7, mcphost-01b 10, mcphost-01 6).
- Every `git diff --name-only` call in `source/`, `tools/`, `.github/` and `runfiles/` passes `--no-renames`.
- No build, test run, audit, or targeted test command was run by the reviewer. `gh pr checks 449` reported no checks on the branch at review time, so CI on commit 646d329f is still the gate before merge.

## Evidence

The prompt listed no screenshots under `evidence/`, and the kitchen has no `evidence/` folder. None viewed.

## Duplicates / conflicts

- One reviewer; nothing to collapse.
