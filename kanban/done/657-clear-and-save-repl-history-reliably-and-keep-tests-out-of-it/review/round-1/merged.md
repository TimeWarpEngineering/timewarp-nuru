# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b16e2c02ab7e93f6d5aa288d4f619880e7c53fbd..63a02d47fb4c63dd4068ea3e2278a3fdb56021be
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:157

Violation. The history mutex does not serialize REPLs in different terminals, although the Design region says a per-user mutex serializes appends and clears with the whole read/replace operation. NamedWaitHandleOptions.CurrentSessionOnly defaults to true, and on Unix that scopes the name to the terminal session (setsid). Trigger (produced): two REPLs of the same app open in two terminal windows; one starts and trims in Load while the other appends. Impact: the append can land between the read and the rename and be lost, or the FileShare.None open can fail with an IOException, which prints a warning and drops the command from the file. Checked with one targeted runfile, run to test this suspected bug: two processes started with `setsid -w` both acquired the mutex with these exact options, while two processes in the same session excluded each other. With CurrentSessionOnly = false the second setsid process was refused, also under Native AOT. Fix: set CurrentSessionOnly = false beside CurrentUserOnly = true. Recurrence: a test that holds the mutex, or runs an append, from a process in a separate session; the current concurrency test uses two objects in one process and cannot catch this.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/repl-history.cs:97

Violation. Clear passes File.Delete directly, and File.Delete throws DirectoryNotFoundException when the parent folder does not exist. GetHistoryFilePath no longer creates that folder, so this change introduces the case. Trigger (produced): the first REPL run for a user with no ~/.nuru/history folder (or a custom HistoryFilePath in a folder not yet created), with clear-history typed before any command was saved. Impact: the user sees `Warning: Could not delete history file ...` although there is nothing to clear. Checked with the same targeted runfile: File.Delete on a file under a missing folder threw DirectoryNotFoundException. Fix: delete only when File.Exists(path) is true, inside the locked action. Recurrence: a test that calls Clear with a history path under a missing folder and asserts that no warning is printed.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/657-clear-and-save-repl-history-reliably-and-keep-tests-out-of-it/work.md:31

Opportunity. The recorded results do not cover the card's done-when that a test run leaves ~/.nuru/history unchanged. Trigger (produced): the record compares the folder before and after one runfile (repl-24) only, while 59 files under tests/ use AddRepl or ReplOptions, and it also reports that an earlier snapshot spanning the build saw a history file timestamp change, with no cause given. Impact: the RR-x-05 outcome is not shown for the combined CI assembly or the standalone phase. Reading the code, the shared switch in tests/Directory.Build.targets should reach them, and the tests found that set PersistHistory = true also set a temporary path, so this is a gap in evidence and not a known failure. Fix: compare names, sizes and modification times under ~/.nuru/history before and after a run that covers the REPL tests in the combined assembly and the standalone phase, and record the command and result under How to validate. Recurrence: Tests_disable_history_by_default already pins the default in whichever mode it runs.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/options/repl-options.cs:37

Opportunity. The default of the public PersistHistory option now depends on the AppContext switch TimeWarp.Nuru.DisableHistoryByDefault, and the file's Design region does not mention it. Trigger (produced): a maintainer reads repl-options.cs and finds a switch whose only setter is tests/Directory.Build.targets. Impact: the switch looks like dead or accidental configuration, and removing it would send tests back to the real history folder. Fix: add one sentence to the Design region saying that the switch turns history off by default for test hosts, that tests/Directory.Build.targets sets it, and that apps keep the default of true. Recurrence: Tests_disable_history_by_default fails if the switch stops working; the Design sentence says why it exists.

## Reviewer summary

Round 1 review of 63a02d47f. The change does what the card asks in the normal single-session case: commands are appended before they execute, clear-history deletes the file, load keeps the newest copy of a repeated command and replaces the file by rename, and tests default to history off through a shared runtime switch.

Four findings are open. M1 (bug): the history mutex is created with the default CurrentSessionOnly=true, so on Linux two REPLs in different terminal sessions hold different locks and one can lose the other's command. M2 (bug): clear-history on a machine with no history folder yet prints a false warning, because File.Delete throws when the parent folder is missing. M3 (suggestion): the recorded results compare ~/.nuru/history before and after only one unrelated runfile, which does not cover the card's done-when for a test run. M4 (nit): the new AppContext switch that changes a public default is not explained in the Design region of repl-options.cs.

I ran two small runfiles in a temporary folder outside the repo, since removed. The first showed that two setsid processes both acquire the mutex as written, and that File.Delete throws DirectoryNotFoundException for a missing folder. The second showed that CurrentSessionOnly=false excludes the second process, also under Native AOT. I did not run the build, test suite, audit or hooks.

The goal restatement matches the task, so no misread was recorded. I added a short Review note to Results in work.md; there is no disposition yet because findings are open. Outside this card's scope, documentation/user/guides/using-repl-mode.md:99 still names the old ~/.nuru_history path; that drift predates this change and is not a finding.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
