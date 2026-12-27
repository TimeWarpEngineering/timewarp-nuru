# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 63a02d47fb4c63dd4068ea3e2278a3fdb56021be..dec63f9845361b1bd70fcc1610cfe01151eaafa3
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:153

Violation, resolved. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex now sets CurrentSessionOnly = false beside CurrentUserOnly = true, WithHistoryFile uses it for every append, load and clear, and the Design region says the lock spans terminal sessions. The new setsid test passed in the recorded standalone run; its missing CI coverage is M5.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:97

Violation, resolved. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear now deletes only when File.Exists(path) is true, inside the locked action. Should_clear_before_the_first_save_without_warning asserts that no warning is printed and no directory is created, and it compiles into the combined assembly as well.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:44

Opportunity, resolved. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md now records names, sizes and modification times before, between and after a combined-assembly run filtered to REPL, Completion, Help and Routing, and a run of the two standalone-list files that use AddRepl or ReplOptions. All three snapshots have the same SHA-256. It attributes the changes seen in the initial fix-pass measurements to task 655 running REPL tests at the same time.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved. The AppContext switch behind the PersistHistory default was undocumented. The Design region now says tests/Directory.Build.targets sets TimeWarp.Nuru.DisableHistoryByDefault to turn persistence off by default in test hosts, while apps keep the default of true.

### M5 — Severity: bug — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:52

Violation. The regression test for M1 never runs in CI. Should_share_history_mutex_across_terminal_sessions is inside #if !JARIBU_MULTI (repl-04-history-persistence.cs:146), so the combined assembly omits it, and repl-04-history-persistence.cs is not in standaloneTests. The Design region of run-standalone-tests.cs says files whose gated cases cannot run in the JARIBU_MULTI assembly are executed there so CI still covers them, as generator-19 and generator-20 are. Trigger (produced): every CI run of this branch, in both the multi and standalone phases. Impact: a later change that drops CurrentSessionOnly = false brings back the lost-command race between terminals and CI stays green. Fix: add Path.Combine(ciDir, "..", "timewarp-nuru-tests", "repl", "repl-04-history-persistence.cs") to standaloneTests and one line for it in that Design region; keep the file in the combined assembly, so no CiTestExcludes entry is needed. Recurrence: a proposed check that every test file with a test method gated by #if !JARIBU_MULTI appears in the standalone list; none was found in the files reviewed.

## Reviewer notes

Reviewed the fix delta 63a02d47f..dec63f984: repl-history.cs, repl-options.cs, repl-04-history-persistence.cs and the updated work.md, plus the tests build targets, the combined-assembly props and the standalone runner that decide where the new tests run. The mutex change covers every history file operation because they all go through WithHistoryFile. The clear change checks for the file inside the lock, so it does not race with another REPL's append. The setsid test holds the mutex on one thread, waits synchronously for the child, and expects exit code 0 only when the child is refused the lock, so it would fail if the lock were session-scoped again. The first-run clear test checks both the missing warning and that no folder is created. The history-folder evidence now covers the combined assembly with the REPL tag and the two standalone-list files that use the REPL. The Design text matches the code. M1 to M4 are fixed. The one new problem is that the setsid test is compiled out of the combined assembly and its file is not in the standalone list, so CI never runs it (M5). No build, test, audit or targeted command was run in this round.
