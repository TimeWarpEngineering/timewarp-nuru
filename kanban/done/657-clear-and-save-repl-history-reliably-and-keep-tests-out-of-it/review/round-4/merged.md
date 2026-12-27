# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 145cf23f071d95dcc5ae2399bceae4b84dc033f5..b5b83004b43c69d988999b80e1113519da35f82c
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:154

Violation, resolved in round 2. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex sets CurrentSessionOnly = false beside CurrentUserOnly = true, and every append, load and clear uses it. The merge in this round's delta keeps that code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:100

Violation, resolved in round 2. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear deletes only when File.Exists(path) is true, inside the locked action, and Should_clear_before_the_first_save_without_warning covers it. The merge in this round's delta keeps both.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:50

Opportunity, resolved in round 2. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md records identical snapshots of the folder around the measured runs, and the resume section records matching hashes around the four history test files after the merge.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved in round 2. The AppContext switch behind the PersistHistory default was undocumented. The Design region says tests/Directory.Build.targets sets it for test hosts and that apps keep the default of true.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:66

Violation, resolved in round 3. The regression test for M1 never ran in CI because it is inside #if !JARIBU_MULTI and its file was not in the standalone list. repl-04-history-persistence.cs is in standaloneTests with its reason in the Design region, and the entry survived the merge of origin/master.

## Reviewer summary

Round 4 reviewed the delta since round 3 (746d3e8f7..b5b83004b). There are no new findings, M1 to M5 stay fixed, and the disposition is clean.

The delta has two parts. The first is the merge of origin/master at 145cf23f0. The second is one behavior change: ReplHistory.Add now writes every accepted command to disk, even when the in-memory list skips it as a consecutive repeat. That fixes a real gap: if another terminal cleared the history, a session repeating its last command would not have saved it. A test covers this case. The extra copies on disk are removed the next time history loads.

After the merge, the branch differs from the merged master only in this task's nine files. No caller of the removed Save method remains in source or tests. Every test that turns persistence on uses a temporary path.

I read the code and the recorded results, and ran no build, tests, audit, hooks or targeted check. The implementer records a passing build and passing runs of the four history test files (8, 15, 11 and 5 tests), with ~/.nuru/history unchanged before and after.

Check two things before merging:
- CI on PR #489 for the merge commit a6abbec76 was still pending when I finished. The local tip b5b83004b adds only a work.md line and was not yet the PR head.
- GitHub reports PR #489 as CONFLICTING. A local trial merge of the branch with current origin/master (0f8f33ade) was clean, so that status may be out of date. Recheck it after the next push.

The goal restatement still matches the task. I added the round 4 result to Results in work.md and left it unstaged.
