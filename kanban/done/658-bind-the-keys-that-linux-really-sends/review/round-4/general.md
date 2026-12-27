# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: e4136298f70328b3e3661c0d99bd0dbab369a973..ae8007f8292127053f31be6ec09e3956ecb8fedd
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:109

Violation in round 1: signal keys were off only inside each ReadKey, so a Ctrl+Z arriving while a key was handled suspended the app. Fixed: ReadLineAsync turns the setting on before the prompt is written and restores it in one finally, so it holds through dispatch, handlers and redraws. The source has not changed since round 3.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:178

Opportunity in round 1: no automated run executed the PTY test. Fixed: the standalone phase runs the PTY driver on Linux and counts a non-zero exit as a failure. The test-standalone job of CI run 52048948713 shows it running.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/repl/repl-session.cs:25

Opportunity in round 1: the Design region said idle Ctrl+C only prints a newline. Fixed: it says Ctrl+C at a Linux prompt copies the selection or cancels the line through the key binding, and that the newline-only behaviour applies where the console raises a signal.

### M4 — Severity: nit — Status: fixed

- Location: changelog.md:46

Opportunity in round 1: no changelog entry. Fixed: the Linux REPL entry is under Unreleased, Fixed. This round's delta moved it below task 655's REPL entry with the wording unchanged, and it merges with master without conflicts.

### M5 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/linux-shortcuts-pty.cs:24

Violation in round 2: the standalone phase started python3, which the CI runner image does not have. Fixed: a C# runfile drives the same 22 cases through util-linux script. The test-standalone job of CI run 52048948713 on b069c0261 now confirms it, with Default 9, Emacs 9, Vi 2 and VSCode 2 passed and 0 failed.

## Reviewer notes

Reviewed the delta from 511ee630c to ae8007f82: one moved changelog entry, the round 3 review records, the resume note and the work.md session note. No source or test file changed, so the round 3 conclusions on the code still hold.

I checked whether the CI timeout that stopped the walk came from this change. It did not: the run on b069c0261 finished green in every job that ran, including the terminal driver in the standalone job. A trial merge with origin/master 0121c6556 had no conflicts, and master's edits to the two shared code files are unrelated to the Linux shortcuts.

The recorded Results and the CI run cover the change. The restatement matches the task. No new findings.
