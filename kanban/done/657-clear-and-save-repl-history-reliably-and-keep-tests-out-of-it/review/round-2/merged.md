# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 63a02d47fb4c63dd4068ea3e2278a3fdb56021be..dec63f9845361b1bd70fcc1610cfe01151eaafa3
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:153

Violation, resolved. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex now sets CurrentSessionOnly = false beside CurrentUserOnly = true, WithHistoryFile uses it for every append, load and clear, and the Design region says the lock spans terminal sessions. The new setsid test passed in the recorded standalone run; its missing CI coverage is M5.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:97

Violation, resolved. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear now deletes only when File.Exists(path) is true, inside the locked action. Should_clear_before_the_first_save_without_warning asserts that no warning is printed and no directory is created, and it compiles into the combined assembly as well.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:44

Opportunity, resolved. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md now records names, sizes and modification times before, between and after a combined-assembly run filtered to REPL, Completion, Help and Routing, and a run of the two standalone-list files that use AddRepl or ReplOptions. All three snapshots have the same SHA-256. It attributes the changes seen in the initial fix-pass measurements to task 655 running REPL tests at the same time.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved. The AppContext switch behind the PersistHistory default was undocumented. The Design region now says tests/Directory.Build.targets sets TimeWarp.Nuru.DisableHistoryByDefault to turn persistence off by default in test hosts, while apps keep the default of true.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:52

Violation. The regression test for M1 never runs in CI. Should_share_history_mutex_across_terminal_sessions is inside #if !JARIBU_MULTI (repl-04-history-persistence.cs:146), so the combined assembly omits it, and repl-04-history-persistence.cs is not in standaloneTests. The Design region of run-standalone-tests.cs says files whose gated cases cannot run in the JARIBU_MULTI assembly are executed there so CI still covers them, as generator-19 and generator-20 are. Trigger (produced): every CI run of this branch, in both the multi and standalone phases. Impact: a later change that drops CurrentSessionOnly = false brings back the lost-command race between terminals and CI stays green. Fix: add Path.Combine(ciDir, "..", "timewarp-nuru-tests", "repl", "repl-04-history-persistence.cs") to standaloneTests and one line for it in that Design region; keep the file in the combined assembly, so no CiTestExcludes entry is needed. Recurrence: a proposed check that every test file with a test method gated by #if !JARIBU_MULTI appears in the standalone list; none was found in the files reviewed.

## Reviewer summary

Round 2 reviewed the fix delta from 63a02d47f to dec63f984. All four round 1 findings are fixed. One new finding is open.

M1: the history mutex now sets CurrentSessionOnly = false, so REPLs in different terminals share one lock. M2: clear-history deletes the file only when it exists, so a first-run clear prints no warning. M3: work.md now records identical snapshots of ~/.nuru/history around a combined-assembly run that includes the REPL tests and around the two standalone-list files that use the REPL. M4: the Design region of repl-options.cs explains the test-only switch.

M5 (bug, open): the new cross-terminal mutex test never runs in CI. It sits inside #if !JARIBU_MULTI, so the combined assembly omits it, and repl-04-history-persistence.cs is not in the standalone list. If the M1 fix were undone, CI would stay green. The fix is to add that file to the standalone list and name it in that runner's Design region.

I read the code and the recorded results. I did not run the build, tests, audit, hooks or any targeted command. The recorded combined run had three zsh completion tests fail because zsh could not be launched; the implementer records all four tests in that file passing with a temporary zsh package. The goal restatement still matches the task, so no misread was recorded. I added round 2 notes to Results in work.md and left them unstaged. There is no disposition yet because M5 is open.

## Reviewer detail

fix pass needed for open findings M5
