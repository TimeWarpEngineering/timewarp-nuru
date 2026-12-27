## Goal (implementer restatement)

Bind the keys that Linux really sends
- **RR-repl-04:** Several default shortcuts cannot be typed on Linux.
- **RR-repl-03:** Ctrl+Z suspends the app, although every profile binds it to Undo.
- **Confirm first:** the key codes that .NET reports for Ctrl+J, Ctrl+_, Ctrl+H and Alt with punctuation, in a pseudo-terminal.
- Bind `(D7, Control)` to undo. Bind `(Enter, Control)` to accept in the binding table and in `GetExitKeys`. Move the Alt actions to chords that have a key code.
- **Confirm the Ctrl+Z fix before writing it.** The proposal is to leave Ctrl+Z unbound on Unix and say so in the profile Design, because Ctrl+_ then does the undo. Ignoring the suspend signal does not work: the terminal discards the key. The round 2 challenger rejected the proposal, because the process still stops and the profile Design chose Undo for that key. The other way is to turn the terminal's signal keys off while the reader waits, but Ctrl+C then arrives as a key too.
- **Done when** a pseudo-terminal test sends the bytes of each documented chord and the documented action runs.
- **Fix:** bind `(D7, Control)` to undo, and `(Enter, Control)` to accept in the binding table **and** in `GetExitKeys`. Move the Alt actions to chords that have a key code. Correct the Oem7 sentence.
- **Fix:** The challenger wrote: "ignore `SIGTSTP` while the session runs so the existing `(Z, Control)` binding runs". That does not work. **Checked here** in a pseudo-terminal: with the signal ignored, the terminal discards the key and the program reads nothing. The key arrives only when the terminal's signal keys are off.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-repl-04, RR-repl-03. If it does not hold in the current code, drop that part and say so in `work.md`.

- M1. Keep Linux signal keys off for the whole line read and check the setting during a handler and after return.
- M2. Run the PTY script in the Linux standalone phase and propagate failures.
- M3. Correct the idle Ctrl+C session Design.
- M4. Document the Linux shortcuts under Unreleased, Fixed.
- M5. Replace the Python driver with a C# runfile that gets its PTY from util-linux `script`, run it from the standalone phase and record that run.

## Session
- Resumed after the CI timeout on PR #490. The earlier checks passed. Moved the Linux entry below the related REPL fix (655) to avoid a concurrent insertion under Fixed on master. No runtime changes were needed. The build, all six files and the audit passed again with the results below.

- Implementation via ganda task work 658 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:04:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 91b78dbc-4181-424f-8a8d-acb2c70c9b66, max-turns 120, artifacts verdict.json — 2026-12-27T02:09:53Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T02:14:50Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T02:32:00Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T02:37:45Z
- Conflict: verify found origin/master (e4136298f) conflicting in changelog.md, source/timewarp-nuru/repl/input/repl-console-reader.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T02:32:19Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:59:26Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5
- Round 3: Done
- Round 4: Done
## Notes

- Confirmed both findings against the claimed source. Before editing, a .NET 11 Linux PTY reported LF as Ctrl+Enter, 0x1f as Ctrl+D7 and BS as Ctrl+Backspace. Alt with =, quote, <, > and _ had no usable key code. Alt+. produced Alt+OemPeriod and Alt+M/P/N produced their letter codes when sent as individual chords.
- With TreatControlCAsInput enabled, the probe read 0x1a and 0x03 as Ctrl+Z and Ctrl+C. The reader restores the previous setting in finally after each line read. Ctrl+C uses the existing copy/cancel binding while editing.
- Physical keys sending identical BS bytes cannot be distinguished. Default and Emacs prefer Ctrl+H for that byte. The word-delete test supplies a distinct Ctrl+Backspace event. Renamed lambda parameters in related regression files to satisfy TWA0023.

- Integrated origin/master at e4136298f. Kept both changelog entries and routed Linux Ctrl+H through task 655’s DispatchKeyAsync before handler lookup. Kept the newer round 2 task records.

## Results

Linux users can undo with Ctrl+Z across all four REPL profiles. The reader keeps signal keys disabled through handlers and redraws, then restores the previous setting before commands run. Ctrl+C copies the selection or cancels the line. Linux standalone CI runs the PTY checks through a C# driver and util-linux `script`, removing the dependency on Python. Default and Emacs also accept Ctrl+_ for undo, Ctrl+J for submission and Ctrl+H for single-character deletion. Alt+M lists completions, Alt+P and Alt+N jump to the beginning and end of history, and Alt+. inserts the last argument. Existing OEM bindings remain available on terminals that report them.

### How to validate

Smoke — Run `./bin/dev build`, then pass the six files below together to `./bin/dev test` in order. The merge fix passed the build and all six files.

- `tests/timewarp-nuru-tests/repl/repl-29b-word-delete-undo-and-edge.cs` passed 7 tests.
- `tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs` passed 11 tests.
- `tests/timewarp-nuru-tests/repl/repl-42-ctrl-c-cancellation.cs` passed 6 tests.
- `tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs` passed 18 tests.
- `tests/timewarp-nuru-tests/repl/repl-50-linux-shortcuts.cs` passed 2 tests.
- `tests/ci-standalone/linux-shortcuts-pty.cs` passed 22 Linux PTY cases. This standalone driver has no `#if !JARIBU_MULTI` guard.
- `./bin/dev test --phase standalone --coverage` previously ran `tests/ci-standalone/run-standalone-tests.cs` (no `#if !JARIBU_MULTI` guard) after moving its PTY comment into Design. All 57 files and the Linux PTY driver passed with zero failures. Coverage was written to `artifacts/coverage/coverage.cobertura.xml`.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 104 unmatched written paths.

Expect — Default and Emacs each pass nine byte sequences. Vi and VSCode each pass the two shared sequences. Ctrl+Z undoes without suspending, Ctrl+C clears the line and the terminal returns to signal mode after submission. The catalog matches the profiles and command cancellation still works.

### Review

- Round 1 (effort 2, roster general), reviewed commit eb5c45f20d7b56a41d322ba225f6685b3f742db2. Open: 1 bug (M1), 1 suggestion (M2), 2 nits (M3, M4). Fixed: 0. Wontfix: 0.
- Fix pass addressed M1 with line-scoped signal handling and a handler regression test, M2 with Linux standalone PTY execution, M3 with the corrected session Design and M4 with an Unreleased entry. Findings are under `review/round-1/`.
- Round 2 (effort 2, roster general), reviewed commit 5118ee310dbb1ad1428f40259681999f34d62b6a. Fixed: M1, M2, M3, M4. Open: 1 bug (M5). Wontfix: 0.
- M5: the standalone phase now starts `python3`, but the self-hosted runner image `twe-runner-02:latest` that runs `test-standalone` for this repo's pull requests has no `python3`. The recorded validation ran the script directly and not the standalone phase.
- M5 addressed by replacing the Python driver with a C# runfile using util-linux `script`. The driver answers cursor position requests and waits for each prompt before sending keys. The standalone runner counts a nonzero exit as a failure.
- Round 3 (effort 3, roster general), reviewed commit 511ee630ce4ecfe2c89dddec19d1b8bb6c714697, including the merge of origin/master e4136298f. Fixed: M1, M2, M3, M4, M5 (2 bugs, 1 suggestion, 2 nits). Open: 0. Wontfix: 0. No new findings.
- Round 4 (effort 1, roster general), reviewed commit ae8007f8292127053f31be6ec09e3956ecb8fedd. The delta since round 3 is one moved changelog entry and kitchen notes. Fixed: M1, M2, M3, M4, M5 (2 bugs, 1 suggestion, 2 nits). Open: 0. Wontfix: 0. No new findings. CI run 52048948713 passed on b069c0261, whose source and tests are the same, and its standalone job passed all 22 PTY cases.
- Disposition: clean after 4 rounds. The records are in `review/review-framework.md` and `review/round-4/merged.md`.
- The restatement matches the task, so no misread was recorded.
