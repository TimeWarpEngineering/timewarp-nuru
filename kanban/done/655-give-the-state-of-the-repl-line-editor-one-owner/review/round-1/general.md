# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e2136553ce870e99df96165a5d461acb989f6f1a..9e0ee166da95322f1ed1a7e0396e05bf39602e84
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: kanban/in-progress/655-give-the-state-of-the-repl-line-editor-one-owner/work.md:31

Opportunity. The recorded results do not cover the change. Trigger (produced): the diff removes state resets from every editing handler and changes search dispatch, tab bindings and all four key-binding profiles, but the record lists only repl-33, repl-33b and repl-40. Impact: nothing recorded shows that the existing tests for the edited behavior still pass. Those are tab cycling (repl-06, 07, 19, 20), key bindings (repl-18, 18b, 23, 23b, 24, 46, 46b, 47), search (repl-25), kill ring (repl-26), undo (repl-27), selection (repl-28, 28b, 44), word operations (repl-29, 29b), basic editing (repl-30) and multiline (repl-32, 45). Fix: run the REPL test files under tests/timewarp-nuru-tests/repl/ with ./bin/dev test and record the result under How to validate. Recurrence: the CI multi-mode run covers these files once the PR is open.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs:102

Opportunity. RR-repl-02 has two halves, a crash and changing the wrong text, and only one of its measured sequences has a direct test (History_replacement_invalidates_yank_pop). The random-key test checks only that nothing throws and that the cursor stays inside the text, so it cannot detect wrong text. Trigger (produced, measured in the task 643 review): (1) `one two`, Home, Shift+Right, Shift+Left, End, Shift+Left, `X` should give `one twX`. (2) `de`, Tab, Up, Tab should not replace the recalled line with a completion of `de`. (3) Ctrl+W, Ctrl+A, Alt+D, Ctrl+E, Ctrl+Y should yank only the second kill. (4) Ctrl+R then Ctrl+D on an empty line should exit at once, not leave an exit flag that swallows the next command. By reading, the new code handles all four. Impact: a later edit to PrepareCommand or to the command-kind registration could bring these back with every test green. Fix: add one deterministic test per sequence to repl-40 that asserts the returned line. Recurrence: those tests.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/repl/input/repl-console-reader.editing.cs:6

Opportunity. Several Design regions still describe the per-handler resets this change removed. Trigger (produced): repl-console-reader.editing.cs:6-9 says delete and backspace reset completion cycling and kill tracking, and that RevertLine clears selection, completion, prefix search and kill tracking. repl-console-reader.history.cs:6 says a history move clears PrefixSearchString. repl-console-reader.cs:22-23 and repl-console-reader.selection.cs:7-8 say history, kill or undo can leave a stale selection, which dispatch now prevents. The Design region of repl-session.cs does not record the new decision to keep one reader per session so that the kill ring and overwrite mode survive a prompt. Impact: Design regions are the intent source here, so the next editor is told to put resets back into handlers, or could return to a reader per prompt. Fix: delete the stale reset sentences, or point them to the dispatch partial, and add one line to repl-session.cs on the session-long reader and what it preserves. Recurrence: state the reset rule only in repl-console-reader.dispatch.cs.

### M4 — Severity: nit — Status: open

- Location: changelog.md:43

Opportunity. The change fixes behavior users can see, but the Unreleased section of changelog.md has no entry. Trigger (produced): this branch does not touch changelog.md, while comparable user-visible fixes are listed under Fixed. Impact: release notes will omit that a REPL crash is gone, that cut text and insert mode now survive a prompt, and that Alt+. keeps empty and quoted arguments. Fix: add one REPL entry under Unreleased, Fixed, with the task number 655. Recurrence: none needed beyond the existing changelog convention.

## Reviewer notes

Reviewed the full source and test diff against the task card, the goal restatement, and the original evidence in task 643.

State ownership (RR-repl-02): every command passes through DispatchKeyAsync, which classifies the bound handler, clears incompatible transient state in PrepareCommand, and then records the command kind. Handlers with no registration fall back to Other, which interrupts every cycle, so forgetting to register one is safe. The profiles and the JSON action registry now bind method groups, so delegate lookup matches in both. Digit handlers are registered when they are bound. I traced the five measured key sequences through the new code and each gives the right result. Search mode now exits into the same dispatch path, which removes the stuck exit flag. The digit argument saturates instead of overflowing.

Session reader (RR-repl-07): history is a live read-only view of the session list, and BeginLine resets the line state, undo stack, selection, search mode and command kind. The kill ring and overwrite mode persist. The reader's own History.Add is gone. The multiline sync removed from HandleEnterAsync was redundant, because UserInput is already current after each handler.

Alt+. (RR-repl-13): the duplicate parser is deleted. QuoteArgument round-trips empty values, spaces, both quote types, single backslashes, double backslashes and a trailing backslash under the rules of CommandLineParser. The changed escaped-space test follows the card, which says to keep the backslash rule, so it is not a weakened check.

The random-key test meets the stated done-when condition, uses the repository's pinned seed convention, and its keys are bound in the Default profile. No product defect was found. The open findings cover recorded test coverage, regression tests for wrong-text cases, stale Design regions and the changelog. The restatement leaves out only the card's optional remark about a Ramani machine, which is not a misread. No targeted command was run.
