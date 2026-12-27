# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 6ca7f4841d787321641f7a96189150a284aa2a9e..04734c8375a5543b1b19ccbbb927fc92bb160a94
- Round: 3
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

Violation. DrawInput started from a saved InputStartRow that went stale when the terminal moved the content between keys (trigger, produced: making the window taller while editing at the bottom row). It overwrote earlier output and left a second copy of the input. Fixed in round 2: GetInputStartRow computes the row from the live cursor, and draw, cursor move and Enter all use it. The round 3 merge did not change this code. Recurrence: Growing_the_window_between_keys_preserves_prior_output_and_one_copy_of_input in repl-43.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/wrapped-line-layout.cs:37

Opportunity. RowsToClear had no production caller and the InputMultilineBuffer.Clear calls had no effect. Fixed in round 2: both are deleted and the buffer is local to the add-line and paste handlers. A search after the merge finds no RowsToClear references in source, tests, documentation, skills or samples.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.multiline.cs:6

Opportunity. The Purpose and Design regions described the deleted multiline renderer. Fixed in round 2: they now cover adding a line and syncing the buffer, and point to DrawInput for drawing. The round 3 merge did not change this file.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/656-redraw-long-multiline-and-pasted-repl-input-correctly/work.md:73

Opportunity. The recorded results covered only repl-04 and repl-43, and deferred wrap and input taller than the window had no scrolling test. Fixed in round 2: work.md records passing runs of 19 REPL test files, and repl-43 has a test for each of those two cases.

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

Violation, constructed. GetInputStartRow divides LastCursorVisualIndex by the current width, but for multiline input that index was padded to whole rows at the width of the previous draw. Trigger (constructed): multiline input, which RR-repl-10 classes as constructed, plus a window width change before the next key. Impact: the redraw can start one row too high and overwrite earlier output, or leave a stale first line. Single-line input is not affected. Fix: remember the width of the last draw, and when it differs recompute the last cursor index and drawn length at the new width. Recurrence: a repl-43 test that changes the width between keys on two-line input. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 3 is done with no open findings. I reviewed what changed since round 2, which is the merge of master (4c76f0da9) that resolved the conflict with task 657, at branch tip 04734c837.

The conflict was in the history file code. Task 657 now appends each command as it is entered and compacts the file on load. This task stores a multiline command as one escaped line. The merged code keeps both: append and compaction escape entries, and load unescapes before removing duplicates. A half-written escaped line still loads without an error. The merge kept master's other changes, and the redraw code is the same as in round 2.

The updated repl-04 test covers an old plain line, a multiline command, an ignored multiline secret and a repeated entry that starts with the marker. The implementer recorded a passing build, 12 passing repl-04 tests and an audit with no failures after the merge. The other REPL test files were not recorded as rerun after the merge, so CI has to cover them. When I looked, pull request 492 was mergeable but showed no CI checks for its head commit, 4c76f0da9.

M1 to M4 stay fixed, and M5 to M8 stay wontfix. M5 is still worth a follow-up card: the completion list can draw over the end of a wrapped line. M6 could go on the same card: input taller than the window leaves repeated copies in scrollback.

The implementer's restatement matches the task, so I recorded no misread. I ran no build, tests or audit. I updated the review disposition in work.md, left it unstaged, and changed no product files.
