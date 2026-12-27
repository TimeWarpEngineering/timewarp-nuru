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

## Session

- Implementation: 01a2b559-30db-7443-96e5-fe874a91ffb4 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:45:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9b49d0f1-31bc-4cdc-943f-948c56943c94, max-turns 120, artifacts verdict.json — 2026-12-27T02:49:42Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

The current reader cleared full rows, kept its pre-write origin, and drew search on one row. The multiline renderer counted logical lines only. Shift+Enter and clipboard paste use the multiline buffer, so this change keeps it for editing. History wrote raw lines and its wildcard regex did not span line breaks.

Measured ReadLineAsync with a fresh TestTerminal at width 80, colors off, a two-character prompt, 2,000 queued a characters and Enter. A 100-character warmup preceded five reads. The median fell from 13.43 ms to 4.05 ms. Output fell from 4,089,003 to 2,007 characters per read. These are in-memory timings, including per-key dispatch, with no real terminal I/O. The test checks redraw count rather than elapsed time.

## Results

The REPL now uses the cursor after writing to locate the start of wrapped input. Editing, selection and history search share the same redraw, and Enter advances from the last input row. Queued text redraws once per run of characters. Multiline commands persist as one escaped history record and ignore patterns match across line breaks.

### How to validate

- Smoke a narrow terminal with the prompt on the bottom row. Type through two wraps, press Home, then Enter. Try Shift+Enter, Ctrl+R and Escape, and paste a long command.
- Expect one copy of the input, output below its last row, and the original multiline input restored after canceling search. Reload history and expect one entry for the multiline command.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed all 9 tests.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-43-wrapped-line-redraw.cs` passed all 18 tests after removing an extra blank line flagged in the combined run.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task store and 104 unmatched written paths.
