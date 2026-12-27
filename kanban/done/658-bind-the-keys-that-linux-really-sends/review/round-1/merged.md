# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 360355fb40cad1bdf4bacb792dd8bb5240567c08..eb5c45f20d7b56a41d322ba225f6685b3f742db2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:180

Violation. Ctrl+Z can still suspend the app while a line is being edited. ReadEditingKey sets TreatControlCAsInput only around each ReadKey and restores it before the handler and redraw run, so signal keys are back on between keys. Trigger (produced): Ctrl+Z arrives while the previous key is still being handled, for example typed-ahead input, keystrokes coalesced by SSH or tmux, or a slow handler such as clipboard paste or completion. Ctrl+C in the same gap raises SIGINT, which only prints a newline, so the line is not cancelled. Evidence: one targeted command, a temporary Python PTY probe that ran repl-50-linux-shortcuts.cs --pty in a non-orphaned foreground process group and sent repeated 0x1a. Reason: to check this suspected race. At 0.3 ms and 3 ms spacing the process stopped with signal 20 (SIGTSTP) on the third key. At 10 ms, 33 ms and 200 ms it did not stop in 30 keys, so the window is narrow. Impact: the RR-repl-03 behaviour remains in that window. Fix: save the setting and turn it on once at the start of ReadLineAsync, before the prompt is written, and restore it in one finally when the method returns. Then call Terminal.ReadKey(true) directly in the loop and delete ReadEditingKey. Commands run after ReadLineAsync returns, so Ctrl+C still cancels them. Update the Design sentence that says 'only during ReadKey'. Recurrence: add a test asserting that TreatControlCAsInput is true while a bound handler runs on Linux and is restored after ReadLineAsync returns. The existing PTY script cannot see a real stop, because pty.fork leaves the child in an orphaned process group where SIGTSTP does not stop it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/repl/repl-50-linux-shortcuts.py:1

Opportunity. No automated run executes the PTY test that is this card's 'Done when' proof. The CI compile picks up only .cs files, the .py file is not named in tests/ci-standalone/run-standalone-tests.cs, .github or tools/dev-cli, and the RunTerminalAsync half of the .cs file is compiled out under JARIBU_MULTI. Trigger (produced): any later change to the reader or to .NET key parsing. Impact: the shared C# test queues ready-made key events and checks only that TreatControlCAsInput is false afterwards, so removing the signal-key handling or the 0x08 mapping would still pass CI. Fix: run the script on Linux from the standalone phase (tests/ci-standalone/run-standalone-tests.cs) and fail that phase on a non-zero exit, or port the driver to a runfile listed there. Recurrence: the CI run itself.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/repl-session.cs:24

Opportunity. The Design region still says 'Idle Ctrl+C only prints a newline; exit with exit or Ctrl+D'. On Linux this change delivers idle Ctrl+C to the reader as a key, and all four profiles bind it to CopyOrCancelLine, so it copies the selection or clears the line. Trigger (produced): Ctrl+C at a Linux prompt. Impact: the Design region is an intent source and now contradicts the behaviour described in repl-console-reader.cs. Fix: say that on Linux idle Ctrl+C goes to the key binding (copy or cancel line), and that the newline-only handler applies where the console still raises the signal. Recurrence: judgment only; no check proposed.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: changelog.md:44

Opportunity. The changelog has no entry for a change users will notice. Its header says all notable changes are documented there, and earlier REPL fixes are listed. Trigger (produced): the next release notes built from Unreleased. Impact: users are not told that Ctrl+Z now undoes instead of suspending on Linux, that Ctrl+C at the prompt now copies or clears the line, that a 0x08 byte now erases one character instead of a word in Default and Emacs, or that Alt+M, Alt+P and Alt+N are new. Fix: add one REPL bullet under Unreleased, Fixed. Recurrence: judgment only; no check proposed.

## Reviewer summary

Round 1 review of task 658 at eb5c45f20. The new bindings are correct and match the card, but a fix pass is needed for four open findings: one bug, one suggestion and two nits.

What works: Ctrl+D7 undoes. Ctrl+Enter submits, in both the binding table and GetExitKeys. Alt+M, Alt+P and Alt+N are added to Default and Emacs, and the catalog has the same rows. The Oem7 sentence is corrected.

Main problem (M1): the reader turns terminal signal keys off only inside each ReadKey call and turns them back on while a key is handled. A Ctrl+Z that arrives in that gap still suspends the app, which is what RR-repl-03 was meant to fix. I reproduced it with a targeted PTY probe under real job control. The app received SIGTSTP on the third Ctrl+Z at 0.3 ms and 3 ms spacing. It did not stop in 30 presses at 10 ms, 33 ms (normal key repeat) or 200 ms, so ordinary typing is mostly safe. Coalesced or typed-ahead input is not. Holding the setting for the whole line read closes the gap.

The others: the PTY test is not run by CI (M2), a Design sentence in repl-session.cs is out of date (M3), and the changelog has no entry (M4).

Checks: I ran only the probe, using the implementer's runfile in --pty mode and a temporary script in /tmp that I have since removed. I did not run the build, test suite or audit; I relied on the recorded Results, which cover the change. The restatement matches the task, so I recorded no misread. The lambda renames in repl-29b, repl-42 and repl-47 change no assertions and are explained in Notes. I added a Review subsection to Results in work.md, with the disposition still pending.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
