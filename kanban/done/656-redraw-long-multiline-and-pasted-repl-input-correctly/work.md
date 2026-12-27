## Goal (implementer restatement)

Redraw long, multiline and pasted REPL input correctly

- **RR-repl-01:** Typing past the terminal width repeats the line when the prompt is on the bottom row.
- **RR-repl-10:** Constructed: multiline editing draws over the screen, and history splits the entry.
- **RR-repl-16:** Pasted text is redrawn in full for each character.
- Work out how many rows scrolled and move the start row by that number. Use the same redraw for search.
- Delete multiline editing if possible. No org app can reach it by default. If it stays, draw it with the same layout and escape line breaks in the history file.
- Draw pasted text once, not once per character. The timings in the repl-16 text are a hypothesis, so measure before and after.
- **Done when** a test terminal that scrolls shows one copy of a line longer than the screen is wide.
- **Where:** `reader.cs:289-305`; `reader.cs:321-332`; `repl/input/wrapped-line-layout.cs:35-41`; `reader.cs:170-188`; `reader.search.cs:217-236`
- **Fix:** after writing the text, work out how many rows scrolled and move the start row up by that number. Moving the cursor relative to where it is also works. On Enter, move to the last row of the input before the newline. Use the same redraw for search.
- **Where:** `reader.multiline.cs:62-108`; `reader.cs:24-25`; `:170-188`; `repl/repl-history.cs:53-60`; `:239-242`
- **Fix:** either delete multiline editing, which no org app can reach by default, or draw both modes with one layout that counts rows from the text. If it stays, escape newlines in the history file and add `RegexOptions.Singleline`.
- **Where:** `reader.cs:214-269`
- **Fix:** while `KeyAvailable` is true and the key is plain text, add it to the buffer and skip the redraw. Draw once at the end.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

- Round 1 M1. Follow the live cursor when the terminal grows between keys.
- Round 1 M2 and M3. Remove obsolete clearing code and correct the multiline design notes.
- Round 1 M4. Exercise deferred wrap and input taller than the window and run the named REPL files.

## Session

- Implementation: 01a2b559-30db-7443-96e5-fe874a91ffb4 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:45:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9b49d0f1-31bc-4cdc-943f-948c56943c94, max-turns 120, artifacts verdict.json — 2026-12-27T02:49:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T02:59:08Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:41:20Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:55:01Z
- Conflict: ci found origin/master (e1626a7fc) conflicting in source/timewarp-nuru/repl/repl-history.cs, tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T05:50:23Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
## Notes

The current reader cleared full rows, kept its pre-write origin, and drew search on one row. The multiline renderer counted logical lines only. Shift+Enter and clipboard paste use the multiline buffer, so this change keeps it for editing. History wrote raw lines and its wildcard regex did not span line breaks.

Measured ReadLineAsync with a fresh TestTerminal at width 80, colors off, a two-character prompt, 2,000 queued a characters and Enter. A 100-character warmup preceded five reads. The median fell from 13.43 ms to 4.05 ms. Output fell from 4,089,003 to 2,007 characters per read. These are in-memory timings, including per-key dispatch, with no real terminal I/O. The test checks redraw count rather than elapsed time.

Round 1 fixes M1–M4. Cursor moves, redraw and Enter now recover the input row from the live cursor and its previous visible offset. Removed RowsToClear and its test. Add-line and paste use local buffers and the design notes point to DrawInput.

## Results

The REPL now uses the cursor after writing and between keys to follow wrapped input as the terminal scrolls or grows. Editing, selection and history search share the same redraw, and Enter advances from the last input row. Queued text redraws once per run of characters. Multiline commands persist as one escaped history record and ignore patterns match across line breaks.

### How to validate

- Smoke a narrow terminal with the prompt on the bottom row. Type through two wraps, press Home, then Enter. Try Shift+Enter, Ctrl+R and Escape, and paste a long command.
- Expect one copy of the input, output below its last row, and the original multiline input restored after canceling search. Reload history and expect one entry for the multiline command.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed all 9 tests.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-43-wrapped-line-redraw.cs` passed all 18 tests after removing an extra blank line flagged in the combined run.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task store and 104 unmatched written paths.

#### Round 1 fix validation

- Smoke a bottom-row prompt and grow the window by three rows after typing ab. Finish typing cd and press Enter.
- Expect the earlier output to remain intact and one copy of > abcd. At exact width expect one wrap even on a terminal that defers it. With six rows of input in a five-row window expect the visible tail followed by a blank row on Enter.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{43,04,06,07,19,20,25,26,27,28,28b,30,31,31b,32,33,33b,44,45}-*.cs` passed all 19 files in order.
- `tests/timewarp-nuru-tests/repl/repl-43-wrapped-line-redraw.cs` passed 20 tests.
- `tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed 9 tests.
- `tests/timewarp-nuru-tests/repl/repl-06-tab-completion-basic.cs` passed 8 tests.
- `tests/timewarp-nuru-tests/repl/repl-07-tab-completion-advanced.cs` passed 10 tests.
- `tests/timewarp-nuru-tests/repl/repl-19-tab-cycling-bug.cs` passed 2 tests.
- `tests/timewarp-nuru-tests/repl/repl-20-double-tab-bug.cs` passed 1 test.
- `tests/timewarp-nuru-tests/repl/repl-25-interactive-history-search.cs` passed 14 tests.
- `tests/timewarp-nuru-tests/repl/repl-26-kill-ring.cs` passed 17 tests.
- `tests/timewarp-nuru-tests/repl/repl-27-undo-redo.cs` passed 15 tests.
- `tests/timewarp-nuru-tests/repl/repl-28-text-selection.cs` passed 12 tests.
- `tests/timewarp-nuru-tests/repl/repl-28b-text-selection-actions.cs` passed 7 tests.
- `tests/timewarp-nuru-tests/repl/repl-30-basic-editing-enhancement.cs` passed 12 tests.
- `tests/timewarp-nuru-tests/repl/repl-31-multiline-buffer.cs` passed 17 tests.
- `tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs` passed 20 tests.
- `tests/timewarp-nuru-tests/repl/repl-32-multiline-editing.cs` passed 9 tests.
- `tests/timewarp-nuru-tests/repl/repl-33-yank-arguments.cs` passed 15 tests.
- `tests/timewarp-nuru-tests/repl/repl-33b-yank-arguments-nth-and-edge.cs` passed 6 tests.
- `tests/timewarp-nuru-tests/repl/repl-44-stale-selection-character-insert.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/repl/repl-45-crlf-clipboard-paste.cs` passed 4 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Two warnings covered one unreadable task store and 104 unmatched paths.

#### CI conflict fix

Merged origin/master (6ca7f4841) into the task branch. Task 657 appends history on Add and compacts it on Load. Both writes now escape multiline entries, and Load decodes before deduplication.

- Smoke with a legacy line, a multiline command, an ignored multiline secret and a repeated marker-prefixed command. Load twice.
- Expect four physical records before compaction and three afterward. The legacy text, original line breaks and literal marker survive. The secret stays out of history.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed all 12 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures. Notices covered another live walk, one unreadable task store and 104 unmatched paths.

### Review disposition

- Three rounds, effort 2 in rounds 1 and 2 and effort 1 in round 3, roster `general`. Outcome: accepted-exceptions, 0 open.
- Round 3 reviewed the merge of master (4c76f0da9), mainly the history file conflict with task 657. No new findings.
- Bug: 1 fixed (M1). Suggestion: 2 fixed (M2, M4), 1 wontfix (M5). Nit: 1 fixed (M3), 3 wontfix (M6, M7, M8).
- M5 wontfix: the completion list drawn over the tail of a wrapped line predates this change and the card does not name it. Follow-up card recommended.
- M6 wontfix: input taller than the window is rewritten into scrollback on each redraw. A windowed redraw is a larger design than this card.
- M7 wontfix: constructed trigger (empty `ContinuationPrompt`).
- M8 wontfix: constructed trigger (window width changed while editing multiline input, which RR-repl-10 classes as constructed).
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/merged.md` (written by the host).
