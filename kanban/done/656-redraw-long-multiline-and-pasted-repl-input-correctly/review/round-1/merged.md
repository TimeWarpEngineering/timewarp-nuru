# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e4136298f70328b3e3661c0d99bd0dbab369a973..0a6628dff564d105a3b6b41ee811ec590ec067ec
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 1 |
| nit | 1 | 0 | 2 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:253

Violation. DrawInput starts from the InputStartRow saved by the previous draw and never re-reads the cursor. Before this change, ClearOccupiedDisplayRows derived the start row from the live cursor (GetCursorPosition().Top minus the row offset of LastCursorVisualIndex), so it followed the content when the terminal moved it. Trigger (produced): the user makes the window taller while a line is being edited at the bottom row; terminals that pull scrollback back in shift the prompt and cursor down, and the next key draws at the old row. A custom key binding that prints a line through the public Write method goes stale the same way. Impact: the redraw overwrites earlier output and leaves a second copy of the input, which is the defect this card removes. Checked with one targeted command: `dotnet run resize.cs` in a /tmp folder, referencing timewarp-nuru.csproj, with a fake terminal that grows by 3 rows before the third key. Reason: to confirm this one suspected bug. Screen after typing abcd: row 4 '> abcd' (over old output 'old1') and row 7 '> ab'. Fix: remember the visual index where the cursor was last placed, and at the start of DrawInput, UpdateCursorPosition and the Enter move compute the start row as live cursor top minus (lastIndex / width - HiddenRows), clamped at 0. Keep the end-of-write calculation for scrolling. The card allows cursor-relative movement. Recurrence: add a repl-43 test where the scrolling terminal grows between keys and the screen must show one copy.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/wrapped-line-layout.cs:44

Opportunity. This change makes code obsolete but keeps it. WrappedLineLayout.RowsToClear has no production caller now; only the test Rows_to_clear_uses_the_larger_occupancy uses it, and the Design region still describes it as the way stale rows are erased. The InputMultilineBuffer.Clear() calls in BeginLine and HandleEnterAsync (repl-console-reader.cs:143 and :154) also have no effect, because every use of the buffer first calls SyncToMultilineBuffer, which replaces its text. Trigger: any reader of this layout code. Impact: a tested helper and a Design rule describe a clearing method the reader no longer uses. Fix: delete RowsToClear, its test and its Design sentence, and drop the two Clear calls. Consider making the buffer a local in the add-line and paste handlers. Recurrence: none needed beyond the deletion.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.multiline.cs:6

Opportunity. The Purpose and Design regions still describe the deleted renderer. They say this partial does rendering, that a MultilineBuffer takes over when a newline is recalled from history, that redraw clears and repaints every input row, and that redraw moves to the first input row and clears all rows. Drawing now lives in DrawInput in repl-console-reader.cs, clears only previously drawn cells, and does not use the buffer. The line 'Recalled history containing newlines switches to multiline rendering' in the repl-console-reader.cs Design region is out of date too. Trigger: the next person or agent editing this file. Impact: Design regions are the intent source for this code, so they would steer a later change wrongly. Fix: reduce the multiline regions to adding lines and buffer syncing, point to DrawInput for drawing, and correct the recalled-history line. Recurrence: author judgment; no check applies.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/656-redraw-long-multiline-and-pasted-repl-input-correctly/work.md:36

Opportunity. The recorded results do not cover the change. DrawInput now serves every REPL edit, selection, search, undo, yank and paste, and queued keys are batched whenever the terminal reports KeyAvailable, yet `### How to validate` records only repl-04 and repl-43. The host verify progress log shows an audit and no test run. Two new branches also lack a scrolling test. ScrollingTerminal wraps immediately, while many real terminals hold the cursor in the last column until the next character, which is what the left == width - 1 branch in TrackEnd handles. No scrolling test uses input taller than the window, which is what HiddenRows handles. Trigger: a regression in another REPL test file, or in deferred wrap on a real terminal. Impact: it would show up only in CI or in use. Fix: run the other REPL test files, at least selection (28, 28b, 44), search (25), multiline (31, 31b, 32), paste (45), clear screen (30) and completion (06, 07, 19, 20), and record the results. Add a deferred-wrap mode to ScrollingTerminal with an exact-width case at the bottom row, and one case taller than its 5 rows. Recurrence: those tests.

### M5 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:155

Opportunity. DisplayCandidates writes its newline from the current cursor row. Trigger (produced): type a line that wraps, move the cursor back to an earlier row, then press Tab with several matches. Impact: the candidate list is written over the wrapped tail of the input, leaving fragments. This is the same fault the card fixes for Enter. Fix: share the 'move to the last input row' step from HandleEnterAsync with the completion listing. Recurrence: a scrolling-terminal test for Tab after Home. Wontfix rationale: it was there before this change, and the card says to change only what it names. Recommended as a follow-up card.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:248

Opportunity. Input taller than the window is written in full on every redraw. Trigger: paste text that needs more rows than the window has, then keep editing. Impact: each redraw pushes the hidden rows into scrollback again, and Home puts the cursor on the top visible row, which shows later text. Fix: draw only the rows around the cursor that fit in the window. Recurrence: a test on input taller than the window that also checks scrollback. Wontfix rationale: the card's done condition is a line wider than the screen, the visible rows stay consistent, and drawing a window of rows is a larger design than this card names.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:277

Violation, constructed. With an empty ContinuationPrompt, a blank line in the middle of multiline input is not drawn. Trigger (constructed): ContinuationPrompt set to an empty string, then two line breaks in a row; the default is '>> ' and the only sample that sets it uses '... '. The visual index is then an exact multiple of the width with the cursor already at column 0, so the newline is skipped, and NextLine does not advance either. Impact: the blank row disappears on screen; the submitted text is correct. Fix: always advance one row when the logical line drew no cells. Recurrence: a test with an empty continuation prompt. Constructed trigger, recorded once; does not block.

## Reviewer summary

I reviewed the diff for task 656 at 0a6628dff. The three named problems are addressed:
- Wrapped input at the bottom row now scrolls as one copy.
- Editing, selection and history search share one redraw, and multiline commands persist as one history record.
- Queued text redraws once per run of characters.

The implementer's restatement matches the task, so I recorded no misread.

Four findings are open, so this round needs a fix pass:
- **M1 (bug, a regression):** the redraw now trusts a saved absolute start row instead of the live cursor. If the terminal content moves between keys, for example when the window is made taller, the next key draws over earlier output and leaves a second copy of the input. I confirmed this with one throwaway script in /tmp. It printed '> abcd' over an old output row and left '> ab' behind.
- **M2:** the change leaves dead code behind.
- **M3:** the Design notes in the multiline partial are out of date.
- **M4:** the recorded tests cover only two REPL test files, although the redraw of every REPL edit changed. Deferred wrap and input taller than the window have no scrolling test.

Three more findings are recorded as wontfix. M5 and M6 are worth a follow-up card: completions listed over the tail of a wrapped line, and scrollback copies when input is taller than the window. M7 needs an empty continuation prompt, which I found nowhere in this repository.

I ran no build, full test run or audit. The host verify node passed its audit, but its progress log shows no test run. I changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
