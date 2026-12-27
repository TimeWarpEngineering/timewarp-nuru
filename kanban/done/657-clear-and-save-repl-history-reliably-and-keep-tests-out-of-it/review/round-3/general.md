# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: dec63f9845361b1bd70fcc1610cfe01151eaafa3..746d3e8f71875f288c0d03c8ec71e77f20e0b44b
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:153

Violation, resolved in round 2. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex sets CurrentSessionOnly = false beside CurrentUserOnly = true, and every append, load and clear uses it. This round's delta does not touch that code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:97

Violation, resolved in round 2. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear deletes only when File.Exists(path) is true, inside the locked action, and Should_clear_before_the_first_save_without_warning covers it. This round's delta does not touch that code.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:47

Opportunity, resolved in round 2. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md records identical snapshots of the folder around a combined-assembly run that includes the REPL tests and around the two standalone-list files that used the REPL at that time. The file added to the list this round, repl-04, sets a temporary HistoryFilePath wherever it turns persistence on.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved in round 2. The AppContext switch behind the PersistHistory default was undocumented. The Design region says tests/Directory.Build.targets sets it for test hosts and that apps keep the default of true.

### M5 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:66

Violation, resolved in this round. The regression test for M1 never ran in CI because it is inside #if !JARIBU_MULTI and its file was not in the standalone list. repl-04-history-persistence.cs is now in standaloneTests with a correct path, and the Design region names it and the reason. It has no CiTestExcludes entry, so its other tests still run in the combined assembly. A regression of the cross-session lock will now fail the standalone phase on Linux.

## Reviewer notes

Reviewed the fix delta dec63f984..746d3e8f7, whose only code change is two added lines in tests/ci-standalone/run-standalone-tests.cs, plus the updated work.md. Also re-read repl-04-history-persistence.cs and repl-history.cs to check how the test behaves under that runner. The listed path resolves to the file. The runner starts each file with its own dotnet run and without JARIBU_MULTI, so the gated setsid test and its probe entry point are compiled in. The probe returns 0 only when the lock is refused, so the test fails if the lock becomes session-scoped again. The runner executes files in parallel, and other tests that persist history share the same per-user mutex. They hold it only for short file operations, and the test waits up to 10 seconds to acquire it, so I see no practical conflict. The new Design line is accurate and follows the existing generator-19 and generator-20 pattern. M5 is fixed and M1 to M4 stay fixed. The record shows repl-04 passing on its own but not a run of the whole standalone runner; I did not raise that as a finding because the entry uses the same form as its neighbours and the CI test-standalone job runs it.
