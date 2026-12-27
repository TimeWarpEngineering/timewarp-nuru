# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: dec63f9845361b1bd70fcc1610cfe01151eaafa3..746d3e8f71875f288c0d03c8ec71e77f20e0b44b
- Round: 3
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
- Location: source/timewarp-nuru/repl/repl-history.cs:153

Violation, resolved in round 2. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex sets CurrentSessionOnly = false beside CurrentUserOnly = true, and every append, load and clear uses it. This round's delta does not touch that code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:97

Violation, resolved in round 2. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear deletes only when File.Exists(path) is true, inside the locked action, and Should_clear_before_the_first_save_without_warning covers it. This round's delta does not touch that code.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:47

Opportunity, resolved in round 2. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md records identical snapshots of the folder around a combined-assembly run that includes the REPL tests and around the two standalone-list files that used the REPL at that time. The file added to the list this round, repl-04, sets a temporary HistoryFilePath wherever it turns persistence on.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved in round 2. The AppContext switch behind the PersistHistory default was undocumented. The Design region says tests/Directory.Build.targets sets it for test hosts and that apps keep the default of true.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:66

Violation, resolved in this round. The regression test for M1 never ran in CI because it is inside #if !JARIBU_MULTI and its file was not in the standalone list. repl-04-history-persistence.cs is now in standaloneTests with a correct path, and the Design region names it and the reason. It has no CiTestExcludes entry, so its other tests still run in the combined assembly. A regression of the cross-session lock will now fail the standalone phase on Linux.

## Reviewer summary

Round 3 reviewed the fix delta from dec63f984 to 746d3e8f7. M5 is fixed, there are no new findings, and nothing is open, so the disposition is clean.

The only code change adds repl-04-history-persistence.cs to the list in tests/ci-standalone/run-standalone-tests.cs, with a matching line in that file's Design region. The cross-terminal mutex test will now run in the CI standalone phase, and the file stays in the combined assembly for its other tests.

I read the code and the recorded results. I did not run the build, tests, audit, hooks or any targeted command. The implementer records a passing build and all 11 tests passing in repl-04 on its own. They do not record a run of the whole standalone runner with the new entry, so the CI test-standalone job will be the first to show that. Check that job before merging.

The goal restatement still matches the task, so no misread was recorded. I added the round 3 result and the disposition to Results in work.md and left it unstaged.
