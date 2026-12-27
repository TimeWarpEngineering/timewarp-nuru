# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 5118ee310dbb1ad1428f40259681999f34d62b6a..511ee630ce4ecfe2c89dddec19d1b8bb6c714697
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:109

Violation in round 1: signal keys were off only inside each ReadKey, so a Ctrl+Z arriving while a key was handled suspended the app. Fixed, and still fixed after the merge with task 655: ReadLineAsync turns the setting on before ReadLineCoreAsync writes the prompt and restores it in one finally, so it holds through dispatch, handlers and redraws. The unit test asserts the setting during a handler and after return.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:178

Opportunity in round 1: no automated run executed the PTY test. Fixed: the standalone phase runs the PTY driver on Linux after the parallel children and counts a non-zero exit as a failure.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/repl/repl-session.cs:25

Opportunity in round 1: the Design region said idle Ctrl+C only prints a newline. Fixed: it says Ctrl+C at a Linux prompt copies the selection or cancels the line through the key binding, and that the newline-only behaviour applies where the console raises a signal.

### M4 — Severity: nit — Status: fixed

- Location: changelog.md:45

Opportunity in round 1: no changelog entry. Fixed: the Linux REPL bullet is under Unreleased, Fixed, and the merge kept it beside task 655's entry.

### M5 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/linux-shortcuts-pty.cs:24

Violation in round 2: the standalone phase started python3, which the CI runner image does not have. Fixed: the .py file is deleted and a C# runfile drives the same 22 cases through util-linux script, answering cursor position requests and waiting for each prompt before sending keys. A missing marker, an early end of output or a timeout throws, so the driver exits non-zero and the phase fails. Evidence: one targeted command, docker run --rm --network none twe-runner-02:latest, which found script, stty and dotnet, found no python3, and returned exit code 7 from a child run under script -q -e. Reason: to check that the replacement can run on the CI image. Results record a passing standalone phase that includes the driver before the merge, and a passing driver run after it.

## Reviewer notes

Reviewed the delta since 5118ee310: the C# PTY driver, the standalone runner, the merge commit 897aed438 and the updated Results. Because the merge brought in task 655's reader rewrite, I also reread the task's full source, test and documentation diff against origin/master e4136298f, plus the new dispatcher, search mode and the CI workflow.

The driver is sound. It waits for a prompt before each case, sends Alt chords as single writes, handles markers split across reads, and has a time limit on every wait. Failures reach the standalone runner as a non-zero exit. The tools it needs are in the CI runner image.

The merge is correct. The Ctrl+H (0x08) mapping runs before the handler lookup in DispatchKeyAsync, so the handler, the command kind and the exit-key check all use the same binding. It still applies only when the profile binds Ctrl+H, so VSCode keeps word deletion. The new bindings use method groups, so task 655's command classification recognises them. Ctrl+J, Ctrl+Z and Ctrl+C typed during history search leave search and then reach the normal bindings. The catalog rows match both profiles.

The recorded Results cover the build, the six touched or related test files and the driver after the merge. The full standalone phase was recorded only before the merge; the files the merge changed were retested, so I did not raise this. The restatement matches the task. No new findings.
