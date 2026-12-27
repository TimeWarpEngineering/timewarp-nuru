# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: eb5c45f20d7b56a41d322ba225f6685b3f742db2..5118ee310dbb1ad1428f40259681999f34d62b6a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:119

Violation in round 1: signal keys were off only inside each ReadKey, so a Ctrl+Z arriving while a key was handled suspended the app. Fixed: ReadLineAsync saves the setting, turns it on before the prompt is written and restores it in one finally; ReadEditingKey is deleted and the Design sentence is updated. Evidence: one targeted command, a temporary Python probe running repl-50-linux-shortcuts.cs --pty in a non-orphaned foreground process group. Reason: the recorded PTY script cannot see a real stop. With 60 Ctrl+Z presses at each of 0.3, 3, 10 and 33 ms spacing the process never stopped, and the line still submitted afterwards. The new unit test asserts the setting during a handler and after return.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:178

Opportunity in round 1: no automated run executed the PTY test. Fixed as asked: the standalone phase now runs the script on Linux after the parallel children and counts a non-zero exit as a failure. The way it is started does not work on the CI runner image; that new defect is tracked as M5.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/repl/repl-session.cs:25

Opportunity in round 1: the Design region said idle Ctrl+C only prints a newline. Fixed: it now says Ctrl+C at a Linux prompt copies the selection or cancels the line through the key binding, and that the newline-only behaviour applies where the console raises a signal.

### M4 — Severity: nit — Status: fixed

- Location: changelog.md:45

Opportunity in round 1: no changelog entry. Fixed: a Linux REPL bullet under Unreleased, Fixed covers Ctrl+Z, Ctrl+C, Ctrl+_, Ctrl+J, the Ctrl+H (0x08) change and Alt+M, Alt+P and Alt+N.

### M5 — Severity: bug — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:182

Violation. The standalone phase starts python3, which the CI runner image does not have. Trigger (produced): the test-standalone job of any pull request from this repo, including this task's own, because workflow.yml sends those jobs to the self-hosted linux runners. Evidence: one targeted command, `docker run --rm --network none --entrypoint /bin/sh twe-runner-02:latest -c 'command -v python3 ...'`, printed 'no python3' and found /usr/bin/script. Reason: to check this suspected failure. The runner Dockerfile in timewarp-infrastructure installs no Python, and the Design region of tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs:12 already says python3 is not in the image. Impact: the phase cannot start the script, so test-standalone fails and the PR cannot go green; the PTY proof also never runs in CI. The recorded Results miss this because they ran the script directly and record no run of the standalone phase. Fix: replace the Python driver with a C# runfile that gets its pty from util-linux `script`, as routing-33b does, run it from the standalone phase, and delete the .py file. The driver has to keep feeding keys and answering cursor position requests; the wait for raw input can become a wait for the prompt, because signal keys are now off before the prompt is written. Do not skip the test when python3 is missing, since that would hide the gap. Adding python3 to the runner image would also work but is a change in another repo that must land first. Update the comments that name the .py file, and record a run of the standalone phase in Results. Recurrence: the test-standalone job itself.

## Reviewer notes

Reviewed the fix delta eb5c45f20..5118ee310: the reader, the session Design, the changelog, the standalone runner, the PTY driver and its runfile, and the updated Results. I also reread the profiles, catalog and docs from the full task diff, the session's Ctrl+C handler, the CI workflow, and the runner image the standalone job uses.

The reader change is correct. The setting is held for the whole line read and restored on every exit path, commands run only after ReadLineAsync returns, so Ctrl+C still cancels them, and other platforms are unchanged. The job-control probe that failed in round 1 now passes at every spacing tried. The new unit test would catch a return to per-key handling. The Design and changelog text match the code.

The standalone wiring runs the script after the parallel children, which avoids a build race, and counts failures properly. Its dependency on python3 is the one defect: the self-hosted runner image does not have it, so the required job would fail (M5). The recorded Results cover the build, touched tests, direct script run and audit, but not a run of the standalone phase that this delta changed; that is part of M5. The restatement matches the task.
