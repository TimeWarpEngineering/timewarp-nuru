## Goal (implementer restatement)

Give the state of the REPL line editor one owner
- **RR-repl-02:** Editing keys can crash the REPL or change the wrong text, because each handler resets shared state by hand.
- **RR-repl-07:** Cut text and insert mode are lost at every prompt.
- **RR-repl-13:** Constructed: Alt+. drops empty arguments and splits values that contain a space.
- The dispatch loop records the kind of the last command as a closed enum and clears everything else before the next handler runs.
- Build one reader per session, and reset only the state of the line (repl-07). Cut text and insert mode then survive a prompt.
- For Alt+., use `CommandLineParser.Parse`, and quote the inserted value when it needs it (repl-13). Leave the backslash rule alone. A test pins it.
- **Done when** a property test with random keys never throws and never moves the cursor outside the text.
- **Fix:** give the state one owner. The dispatch loop sets the kind of the last command, as a closed enum, and clears everything else before it calls the next handler.
- **Fix:** build one reader per session, and reset only the per-line state in `ReadLineAsync`. Delete the reader's `History.Add`.
- **Fix:** delete `ParseHistoryArguments` (83 lines), call `CommandLineParser.Parse`, and quote the result when it needs it.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Implementing task 655 in the claimed worktree.

Confirmed the duplicated dispatch in search, manual handler resets, per-prompt reader allocation, copied history, and independent argument parser before changing them. The configured action determines the command kind, including digit and completion bindings. The property test uses the repository's pinned CsCheck seed and honors CsCheck_Seed.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:59:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d7298b81-76e9-41e0-ba1b-2eb61a3a54f7, max-turns 200, artifacts verdict.json — 2026-12-27T01:03:22Z

## Results

The REPL now keeps one reader per interactive session. Kill-ring contents and overwrite mode survive prompts, while dispatch ends incompatible editing sequences before invoking the next action. History comes from the session. Alt+. and indexed yanks use the command parser and preserve empty, quoted and space-containing arguments when the line is submitted.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero errors after resolving analyzer diagnostics.
- Run `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{33-,40-,33b-}*.cs` in one invocation. After correcting analyzer diagnostics, all three files passed.
- `repl-33-yank-arguments.cs` passed 15 tests including argument round trips and literal backslashes before spaces.
- `repl-40-reader-state-desync.cs` passed 7 tests including random dispatch, interrupted yank-pop and cross-prompt editing.
- `repl-33b-yank-arguments-nth-and-edge.cs` passed 6 tests including indexed yanks and cycling.
- Smoke in the REPL by typing `xun abc`, pressing Ctrl+U, Insert, Enter, Ctrl+Y, Home and typing `r`. Expect `run abc`. Recall a shorter history entry after a yank and press Alt+Y. Expect the recalled line to stay unchanged.
- Expect every generated key to leave the cursor between zero and the text length inclusive, without an exception.
- `ganda repo audit --fix` passed 48 checks with no failures. Warnings covered a live-task store read failure and 104 unmatched written paths.

### Review

- Round 1 (effort 3, general), reviewed at 9e0ee166d: no bugs, 3 suggestions and 1 nit open. No disposition yet. Fix pass needed.
- M1 (suggestion): the recorded results cover 3 REPL test files, but the change edits every editing handler.
- M2 (suggestion): four of the five key sequences measured for RR-repl-02 have no regression test of the resulting text.
- M3 (suggestion): Design regions still describe the per-handler resets, and none records the one-reader-per-session decision.
- M4 (nit): `changelog.md` has no entry for the user-visible REPL fixes.
- The goal restatement matches the task. Findings: `review/round-1/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
