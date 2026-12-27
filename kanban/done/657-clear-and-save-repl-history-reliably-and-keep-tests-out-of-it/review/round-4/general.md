# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 145cf23f071d95dcc5ae2399bceae4b84dc033f5..b5b83004b43c69d988999b80e1113519da35f82c
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:154

Violation, resolved in round 2. The history mutex was scoped to one terminal session, so two REPLs in different terminals held different locks and one could lose the other's command. CreateHistoryMutex sets CurrentSessionOnly = false beside CurrentUserOnly = true, and every append, load and clear uses it. The merge in this round's delta keeps that code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-history.cs:100

Violation, resolved in round 2. clear-history under a missing history folder printed a false warning because File.Delete threw DirectoryNotFoundException. Clear deletes only when File.Exists(path) is true, inside the locked action, and Should_clear_before_the_first_save_without_warning covers it. The merge in this round's delta keeps both.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:50

Opportunity, resolved in round 2. The record did not show that a test run leaves ~/.nuru/history unchanged. work.md records identical snapshots of the folder around the measured runs, and the resume section records matching hashes around the four history test files after the merge.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/options/repl-options.cs:6

Opportunity, resolved in round 2. The AppContext switch behind the PersistHistory default was undocumented. The Design region says tests/Directory.Build.targets sets it for test hosts and that apps keep the default of true.

### M5 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:66

Violation, resolved in round 3. The regression test for M1 never ran in CI because it is inside #if !JARIBU_MULTI and its file was not in the standalone list. repl-04-history-persistence.cs is in standaloneTests with its reason in the Design region, and the entry survived the merge of origin/master.

## Reviewer notes

Reviewed the delta 746d3e8f7..b5b83004b: the merge of origin/master at 145cf23f0, its hand-resolved files (repl-history.cs and repl-04-history-persistence.cs), and the change to ReplHistory.Add. Add now skips a consecutive repeat only in memory and always appends to disk under the shared mutex, so a repeat after another terminal clears the file is saved and the cleared entries are not replayed. Load still keeps the newest copy of each command and rewrites the file when it held duplicates, so the extra lines on disk do not outlast the next start. The updated test asserts the in-memory count, the repeated line on disk, the empty history after a clear, and the single line after the later repeat. The Design region matches the new behavior. The merge left no conflict markers and no caller of the removed Save method in source or tests, and the branch differs from the merged master only in this task's files. Every test that turns persistence on sets a temporary path. The recorded results cover the change. The goal restatement matches the task. No new findings. No build, test, audit or targeted check was run.
