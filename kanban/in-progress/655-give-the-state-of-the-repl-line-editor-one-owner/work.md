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

- Fix pass 2 covers M1 through M4 with REPL suite evidence, four exact reader outcomes, corrected Design regions and release notes.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:29:04Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:48:01Z
- Conflict: ci found origin/master (b4b3782a0) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T01:41:40Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:51:48Z

## Results

The REPL now keeps one reader per interactive session. Kill-ring contents and overwrite mode survive prompts, while dispatch ends incompatible editing sequences before invoking the next action. History comes from the session. Alt+. and indexed yanks use the command parser and preserve empty, quoted and space-containing arguments when the line is submitted.

### How to validate

- Smoke with `./bin/dev build`. The build passed.
- Run `./bin/dev test tests/timewarp-nuru-tests/repl/*.cs`. All 55 files have standalone guards. The first run passed 12 files and found analyzer errors in 43. Corrected fixture names, unused handler arguments, lambda bodies, nested conditionals and collection initialization without changing the assertions.
- Retry with `./bin/dev test $(awk '/^FAIL /{print $2}' first-run.log)` using the saved output of the first run. All 43 passed in sequence. Expect four existing skips for help formatting (task 069) and one for literal Tab insertion.
- The four new reader tests expect `one twX` after reselecting, `status` after interrupting completion with history, ` one` after separate kills, and EOF followed by an intact `status` after Ctrl+R and Ctrl+D.
- `repl-01-session-lifecycle.cs` passed 11 tests on retry.
- `repl-02-command-parsing.cs` passed 9 tests.
- `repl-03-history-management.cs` passed 8 tests on retry.
- `repl-03b-history-security.cs` passed 15 tests.
- `repl-04-history-persistence.cs` passed 8 tests on retry.
- `repl-05-console-input.cs` passed 10 tests on retry.
- `repl-06-tab-completion-basic.cs` passed 8 tests on retry.
- `repl-07-tab-completion-advanced.cs` passed 10 tests on retry.
- `repl-08-syntax-highlighting.cs` passed 9 tests on retry.
- `repl-09-builtin-commands.cs` passed 8 tests.
- `repl-10-error-handling.cs` passed 8 tests on retry.
- `repl-11-display-formatting.cs` passed 9 tests on retry.
- `repl-12-configuration.cs` passed 9 tests on retry.
- `repl-13-nuruapp-integration.cs` passed 8 tests on retry.
- `repl-14-performance.cs` passed 7 tests on retry.
- `repl-15-edge-cases.cs` passed 8 tests on retry.
- `repl-16-enum-completion.cs` passed 7 tests on retry.
- `repl-17-sample-validation.cs` passed 15 tests on retry.
- `repl-18-psreadline-keybindings.cs` passed 12 tests on retry.
- `repl-18b-psreadline-keybindings-history.cs` passed 13 tests on retry.
- `repl-19-tab-cycling-bug.cs` passed 2 tests on retry.
- `repl-20-double-tab-bug.cs` passed 1 test on retry.
- `repl-21-escape-clears-line.cs` passed 3 tests on retry.
- `repl-22-prompt-display-no-arrow-history.cs` passed 5 tests on retry.
- `repl-23-key-binding-profiles.cs` passed 7 tests, skipped 4 on retry.
- `repl-23b-key-binding-profiles-shift-enter.cs` passed 4 tests on retry.
- `repl-24-custom-key-bindings.cs` passed 26 tests.
- `repl-25-interactive-history-search.cs` passed 14 tests on retry.
- `repl-26-kill-ring.cs` passed 17 tests on retry.
- `repl-27-undo-redo.cs` passed 15 tests on retry.
- `repl-28-text-selection.cs` passed 12 tests on retry.
- `repl-28b-text-selection-actions.cs` passed 7 tests on retry.
- `repl-29-word-operations.cs` passed 9 tests on retry.
- `repl-29b-word-delete-undo-and-edge.cs` passed 7 tests on retry.
- `repl-30-basic-editing-enhancement.cs` passed 12 tests on retry.
- `repl-31-multiline-buffer.cs` passed 17 tests.
- `repl-31b-multiline-buffer-editing.cs` passed 20 tests.
- `repl-32-multiline-editing.cs` passed 9 tests on retry.
- `repl-33-yank-arguments.cs` passed 15 tests.
- `repl-33b-yank-arguments-nth-and-edge.cs` passed 6 tests.
- `repl-36-run-repl-async-inline.cs` passed 1 test.
- `repl-37-quoted-strings.cs` passed 14 tests, skipped 1 on retry.
- `repl-38-auto-start-when-empty.cs` passed 7 tests on retry.
- `repl-39-no-duplicate-options.cs` passed 3 tests on retry.
- `repl-40-reader-state-desync.cs` passed 11 tests.
- `repl-41-lowsev-sweep.cs` passed 5 tests on retry.
- `repl-42-ctrl-c-cancellation.cs` passed 6 tests on retry.
- `repl-43-wrapped-line-redraw.cs` passed 15 tests on retry.
- `repl-44-stale-selection-character-insert.cs` passed 3 tests on retry.
- `repl-45-crlf-clipboard-paste.cs` passed 4 tests on retry.
- `repl-46-key-binding-config-loader.cs` passed 8 tests.
- `repl-46b-key-binding-config-search.cs` passed 5 tests on retry.
- `repl-47-key-binding-catalog.cs` passed 18 tests on retry.
- `repl-48-run-repl-async-stub-message.cs` passed 1 test.
- `repl-49-redirected-input.cs` passed 6 tests on retry.
- Smoke in the REPL by typing `xun abc`, pressing Ctrl+U, Insert, Enter, Ctrl+Y, Home and typing `r`. Expect `run abc`. Recall a shorter history entry after a yank and press Alt+Y. Expect the recalled line to stay unchanged.
- Expect every generated key to leave the cursor between zero and the text length inclusive, without an exception.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices. Task 657 is in a separate live walk, one live task store read failed, and 104 written paths were unmatched.

#### Fix pass 3

- Smoke with `git diff origin/master -- changelog.md`. Expect only the task 655 REPL entry added under Unreleased → Fixed. A byte comparison confirmed the task 654 Search entry and all other upstream text survived unchanged from b4b3782a0.
- `./bin/dev build` passed on the resolved tree.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` passed both files in sequence.
- `green-key-01-rules.cs` passed all 16 tests.
- `pull-request-build-01-classifier.cs` passed all 23 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Two warnings covered one unreadable live task and 104 unmatched paths.

#### Verify follow-up

No product change: verify found only missing task 655 work notes on origin-home.

- Smoke with `ganda kanban reconcile --task-id 655 --dry-run`. Expect no drift after `ganda kanban reconcile --task-id 655` landed the missing notes.
- `ganda repo audit --fix` passed 48 checks with zero failures. One live task store read failed and 104 paths were unmatched. No test files changed or were named in the finding.

### Review

- Round 1 (effort 3, general), reviewed at 9e0ee166d: no bugs, 3 suggestions and 1 nit open. No disposition yet. Fix pass needed.
- M1 (suggestion): the recorded results cover 3 REPL test files, but the change edits every editing handler.
- M2 (suggestion): four of the five key sequences measured for RR-repl-02 have no regression test of the resulting text.
- M3 (suggestion): Design regions still describe the per-handler resets, and none records the one-reader-per-session decision.
- M4 (nit): `changelog.md` has no entry for the user-visible REPL fixes.
- The goal restatement matches the task. Findings: `review/round-1/merged.md`.
- Round 2 (effort 3, general), reviewed the fix delta at c638dc26c: M1, M2, M3 and M4 are fixed, with no new findings.
- Round 3 (effort 1, general), reviewed the merge of origin/master and the work notes at 8a2871f8a: the only conflict was in `changelog.md` and both entries survive. REPL source and tests are unchanged since round 2. No new findings.
- Final counts: 0 open, 4 fixed (3 suggestions, 1 nit), 0 wontfix.
- Disposition: clean. Paths: `review/review-framework.md`, `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

### Fix pass 2

- M1 and M2 are covered by the per-file results and the four reader regressions above.
- M3 and M4 are covered by the dispatch and session Design notes and the Unreleased Fixed entry for 655.
- Round 2: Done
- Round 3: Done
