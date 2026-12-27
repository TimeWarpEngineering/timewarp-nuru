# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0a6628dff564d105a3b6b41ee811ec590ec067ec..ba92439a58b2c4c8debdb9d5f2ea179e06d2a8ef
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 1 |
| nit | 0 | 1 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:246

Violation. DrawInput started from a saved InputStartRow and went stale when the terminal moved the content between keys (trigger, produced: making the window taller while editing at the bottom row), which overwrote earlier output and left a second copy of the input. Fixed: InputStartRow is removed. GetInputStartRow computes the row from the live cursor top, LastCursorVisualIndex and HiddenRows, and DrawInput, UpdateCursorPosition and the Enter move all use it. Clear screen resets the same state. Recurrence: Growing_the_window_between_keys_preserves_prior_output_and_one_copy_of_input in repl-43.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/wrapped-line-layout.cs:37

Opportunity. RowsToClear had no production caller and the InputMultilineBuffer.Clear calls had no effect. Fixed: RowsToClear, its test and its Design sentence are deleted, both Clear calls are gone, and the buffer is a local created by CreateMultilineBuffer in the add-line and paste handlers. A search of source, tests, documentation and skills finds no leftover references.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.multiline.cs:6

Opportunity. The Purpose and Design regions described the deleted multiline renderer. Fixed: they now cover adding a line and syncing the buffer and point to DrawInput for drawing. The recalled-history line in the repl-console-reader.cs Design region is corrected too.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/656-redraw-long-multiline-and-pasted-repl-input-correctly/work.md:73

Opportunity. The recorded results covered only repl-04 and repl-43, and deferred wrap and input taller than the window had no scrolling test. Fixed: work.md records passing runs of 19 REPL test files, including all the selection, search, multiline, paste, clear-screen and completion files that were asked for. repl-43 gained Deferred_wrap_at_bottom_margin_advances_once_at_exact_width and Input_taller_than_window_keeps_the_visible_tail_aligned. I read both tests against the code and their expected screens are right.

### M5 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:155

Opportunity. DisplayCandidates writes its newline from the current cursor row. Trigger (produced): type a line that wraps, move the cursor back to an earlier row, then press Tab with several matches. Impact: the candidate list is written over the wrapped tail of the input. Fix: share the 'move to the last input row' step from HandleEnterAsync with the completion listing. Recurrence: a scrolling-terminal test for Tab after Home. Wontfix rationale: it was there before this change, and the card says to change only what it names. Recommended as a follow-up card.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:249

Opportunity. Input taller than the window is written in full on every redraw. Trigger: paste text that needs more rows than the window has, then keep editing. Impact: each redraw pushes the hidden rows into scrollback again, and Home puts the cursor on the top visible row, which shows later text. Fix: draw only the rows around the cursor that fit in the window. Recurrence: a test that also checks scrollback. Wontfix rationale: the card's done condition is a line wider than the screen, the visible rows stay consistent, and drawing a window of rows is a larger design than this card names.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:279

Violation, constructed. With an empty ContinuationPrompt, a blank line in the middle of multiline input is not drawn. Trigger (constructed): ContinuationPrompt set to an empty string, then two line breaks in a row. Impact: the blank row disappears on screen; the submitted text is correct. Fix: always advance one row when the logical line drew no cells. Recurrence: a test with an empty continuation prompt. Wontfix rationale: constructed trigger, recorded once; does not block.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.cs:246

Violation, constructed. GetInputStartRow divides LastCursorVisualIndex by the current width, but for multiline input that index was padded to whole rows at the width of the previous draw. Trigger (constructed): multiline input, which RR-repl-10 classes as constructed, plus a window width change before the next key. Example by arithmetic, not run: '> abc' then '>> xy' at width 80 gives index 85; at width 40 that is row offset 2 while the real offset is 1, so the redraw starts one row too high and overwrites earlier output. Widening to 160 gives offset 0 and leaves a stale first line. Single-line input is not affected. Fix: remember the width of the last draw, and when it differs recompute the last cursor index and drawn length from the text at the new width. Recurrence: a repl-43 test that changes the width between keys on two-line input. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

I reviewed the fix pass for task 656 (commit 2916c1205, branch tip ba92439a5) against the four findings left open in round 1. All four are fixed and nothing is open.

- **M1 (bug):** the redraw, cursor moves and Enter now work out the input's first row from the live cursor instead of a saved row. A new test grows the window between keys and expects the old output to stay and one copy of the input.
- **M2:** the unused row-clearing helper, its test and the buffer clears are gone, and the multiline buffer is now local to the add-line and paste handlers.
- **M3:** the design notes now match the code.
- **M4:** new tests cover delayed wrapping at the exact width and input taller than the window. The implementer recorded passing runs for 19 REPL test files, including every one round 1 asked for.

I added one new nit, M8, marked wontfix. If the window width changes while multiline input is being edited, the next redraw can start on the wrong row. I found this by reading the code and working the arithmetic, not by running it. The original repository review classes multiline input as a constructed trigger, so it does not block.

M5, M6 and M7 stay wontfix. M5 is worth a follow-up card: the completion list draws over the end of a wrapped line. M6 could go on the same card: input taller than the window leaves repeated copies in scrollback.

The implementer's restatement matches the task, so I recorded no misread. I ran no build, tests or audit and relied on the recorded results. The remaining REPL test files are not in that record and are left to CI. I added the review disposition (accepted-exceptions) to work.md, left it unstaged, and changed no product files.
