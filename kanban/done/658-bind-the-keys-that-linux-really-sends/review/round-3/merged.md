# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 5118ee310dbb1ad1428f40259681999f34d62b6a..511ee630ce4ecfe2c89dddec19d1b8bb6c714697
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:109

Violation in round 1: signal keys were off only inside each ReadKey, so a Ctrl+Z arriving while a key was handled suspended the app. Fixed, and still fixed after the merge with task 655: ReadLineAsync turns the setting on before ReadLineCoreAsync writes the prompt and restores it in one finally, so it holds through dispatch, handlers and redraws. The unit test asserts the setting during a handler and after return.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:178

Opportunity in round 1: no automated run executed the PTY test. Fixed: the standalone phase runs the PTY driver on Linux after the parallel children and counts a non-zero exit as a failure.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-session.cs:25

Opportunity in round 1: the Design region said idle Ctrl+C only prints a newline. Fixed: it says Ctrl+C at a Linux prompt copies the selection or cancels the line through the key binding, and that the newline-only behaviour applies where the console raises a signal.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: changelog.md:45

Opportunity in round 1: no changelog entry. Fixed: the Linux REPL bullet is under Unreleased, Fixed, and the merge kept it beside task 655's entry.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/linux-shortcuts-pty.cs:24

Violation in round 2: the standalone phase started python3, which the CI runner image does not have. Fixed: the .py file is deleted and a C# runfile drives the same 22 cases through util-linux script, answering cursor position requests and waiting for each prompt before sending keys. A missing marker, an early end of output or a timeout throws, so the driver exits non-zero and the phase fails. Evidence: one targeted command, docker run --rm --network none twe-runner-02:latest, which found script, stty and dotnet, found no python3, and returned exit code 7 from a child run under script -q -e. Reason: to check that the replacement can run on the CI image. Results record a passing standalone phase that includes the driver before the merge, and a passing driver run after it.

## Reviewer summary

Round 3 review of task 658 at 511ee630c found no open findings, so the disposition is clean. It covered the fix for M5 and the merge of origin/master e4136298f, which brought in task 655's REPL editor rewrite.

M5 is fixed. The Python driver is gone. A C# runfile, tests/ci-standalone/linux-shortcuts-pty.cs, now gets its terminal from util-linux `script`, and the standalone phase runs it on Linux and counts a non-zero exit as a failure. The CI runner image has `script`, `stty` and `dotnet`, and `script -e` passes the child's exit code through there.

The merge kept the behaviour. Signal keys stay off for the whole line read and are restored afterwards. The Ctrl+H handling moved into task 655's shared key dispatcher, before the handler lookup. The new bindings, the catalog rows and both changelog entries survived. M1 to M4 remain fixed.

Check I ran: throwaway containers of twe-runner-02:latest with no network, to confirm the tools M5 depends on. I did not run the build, tests, audit or hooks. The recorded Results show the build, six test files and the 22-case terminal driver passing after the merge. The full standalone phase passed before the merge and was not recorded again after it, so this PR's test-standalone job will be its first run on the merged code.

Not raised as a finding: documentation/developer/design/completion/completion-engine-architecture.md:562 still calls the show-all chord Alt+=. That is an old design table outside this change.

I added the round 3 result and the clean disposition to Results in work.md and left the file unstaged. The restatement matches the task, so I recorded no misread.
