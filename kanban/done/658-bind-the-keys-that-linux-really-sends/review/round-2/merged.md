# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: eb5c45f20d7b56a41d322ba225f6685b3f742db2..5118ee310dbb1ad1428f40259681999f34d62b6a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:119

Violation in round 1: signal keys were off only inside each ReadKey, so a Ctrl+Z arriving while a key was handled suspended the app. Fixed: ReadLineAsync saves the setting, turns it on before the prompt is written and restores it in one finally; ReadEditingKey is deleted and the Design sentence is updated. Evidence: one targeted command, a temporary Python probe running repl-50-linux-shortcuts.cs --pty in a non-orphaned foreground process group. Reason: the recorded PTY script cannot see a real stop. With 60 Ctrl+Z presses at each of 0.3, 3, 10 and 33 ms spacing the process never stopped, and the line still submitted afterwards. The new unit test asserts the setting during a handler and after return.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:178

Opportunity in round 1: no automated run executed the PTY test. Fixed as asked: the standalone phase now runs the script on Linux after the parallel children and counts a non-zero exit as a failure. The way it is started does not work on the CI runner image; that new defect is tracked as M5.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-session.cs:25

Opportunity in round 1: the Design region said idle Ctrl+C only prints a newline. Fixed: it now says Ctrl+C at a Linux prompt copies the selection or cancels the line through the key binding, and that the newline-only behaviour applies where the console raises a signal.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: changelog.md:45

Opportunity in round 1: no changelog entry. Fixed: a Linux REPL bullet under Unreleased, Fixed covers Ctrl+Z, Ctrl+C, Ctrl+_, Ctrl+J, the Ctrl+H (0x08) change and Alt+M, Alt+P and Alt+N.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:182

Violation. The standalone phase starts python3, which the CI runner image does not have. Trigger (produced): the test-standalone job of any pull request from this repo, including this task's own, because workflow.yml sends those jobs to the self-hosted linux runners. Evidence: one targeted command, `docker run --rm --network none --entrypoint /bin/sh twe-runner-02:latest -c 'command -v python3 ...'`, printed 'no python3' and found /usr/bin/script. Reason: to check this suspected failure. The runner Dockerfile in timewarp-infrastructure installs no Python, and the Design region of tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs:12 already says python3 is not in the image. Impact: the phase cannot start the script, so test-standalone fails and the PR cannot go green; the PTY proof also never runs in CI. The recorded Results miss this because they ran the script directly and record no run of the standalone phase. Fix: replace the Python driver with a C# runfile that gets its pty from util-linux `script`, as routing-33b does, run it from the standalone phase, and delete the .py file. The driver has to keep feeding keys and answering cursor position requests; the wait for raw input can become a wait for the prompt, because signal keys are now off before the prompt is written. Do not skip the test when python3 is missing, since that would hide the gap. Adding python3 to the runner image would also work but is a change in another repo that must land first. Update the comments that name the .py file, and record a run of the standalone phase in Results. Recurrence: the test-standalone job itself.

## Reviewer summary

Round 2 review of task 658 at 5118ee310, covering the fix pass in 893adbe8f. All four round 1 findings are fixed, but the fix for M2 adds one new bug (M5), so another fix pass is needed.

M1 is fixed. The reader now turns signal keys off once for the whole line read and restores the setting before commands run. I repeated the round 1 job-control probe: 60 Ctrl+Z presses at each of 0.3, 3, 10 and 33 ms spacing, and the app never stopped. In round 1 it stopped on the third press at 0.3 and 3 ms.

M2, M3 and M4 are fixed. The standalone phase runs the PTY script and counts a failure, the session Design matches the behaviour, and the changelog has an entry.

New bug M5: the standalone phase starts python3, but the self-hosted runner image that runs this repo's pull requests has no python3. The test-standalone job would fail on this task's own PR. A Design note in repl-adjacent test routing-33b already records that python3 is missing from the image. The recorded validation ran the script directly on a developer machine and does not record a run of the standalone phase.

Checks I ran: the job-control probe for M1 (a temporary script in /tmp, since removed), and a throwaway container of twe-runner-02:latest with no network to look for python3. I did not run the build, test suite, audit or hooks. I added the round 2 lines to Results in work.md, with disposition still pending. The restatement matches the task, so I recorded no misread.

## Reviewer detail

fix pass needed for open findings M5
