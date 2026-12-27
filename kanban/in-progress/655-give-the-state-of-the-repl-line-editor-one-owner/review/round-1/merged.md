# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e2136553ce870e99df96165a5d461acb989f6f1a..9e0ee166da95322f1ed1a7e0396e05bf39602e84
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/655-give-the-state-of-the-repl-line-editor-one-owner/work.md:31

Opportunity. The recorded results do not cover the change. Trigger (produced): the diff removes state resets from every editing handler and changes search dispatch, tab bindings and all four key-binding profiles, but the record lists only repl-33, repl-33b and repl-40. Impact: nothing recorded shows that the existing tests for the edited behavior still pass. Those are tab cycling (repl-06, 07, 19, 20), key bindings (repl-18, 18b, 23, 23b, 24, 46, 46b, 47), search (repl-25), kill ring (repl-26), undo (repl-27), selection (repl-28, 28b, 44), word operations (repl-29, 29b), basic editing (repl-30) and multiline (repl-32, 45). Fix: run the REPL test files under tests/timewarp-nuru-tests/repl/ with ./bin/dev test and record the result under How to validate. Recurrence: the CI multi-mode run covers these files once the PR is open.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs:102

Opportunity. RR-repl-02 has two halves, a crash and changing the wrong text, and only one of its measured sequences has a direct test (History_replacement_invalidates_yank_pop). The random-key test checks only that nothing throws and that the cursor stays inside the text, so it cannot detect wrong text. Trigger (produced, measured in the task 643 review): (1) `one two`, Home, Shift+Right, Shift+Left, End, Shift+Left, `X` should give `one twX`. (2) `de`, Tab, Up, Tab should not replace the recalled line with a completion of `de`. (3) Ctrl+W, Ctrl+A, Alt+D, Ctrl+E, Ctrl+Y should yank only the second kill. (4) Ctrl+R then Ctrl+D on an empty line should exit at once, not leave an exit flag that swallows the next command. By reading, the new code handles all four. Impact: a later edit to PrepareCommand or to the command-kind registration could bring these back with every test green. Fix: add one deterministic test per sequence to repl-40 that asserts the returned line. Recurrence: those tests.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/repl-console-reader.editing.cs:6

Opportunity. Several Design regions still describe the per-handler resets this change removed. Trigger (produced): repl-console-reader.editing.cs:6-9 says delete and backspace reset completion cycling and kill tracking, and that RevertLine clears selection, completion, prefix search and kill tracking. repl-console-reader.history.cs:6 says a history move clears PrefixSearchString. repl-console-reader.cs:22-23 and repl-console-reader.selection.cs:7-8 say history, kill or undo can leave a stale selection, which dispatch now prevents. The Design region of repl-session.cs does not record the new decision to keep one reader per session so that the kill ring and overwrite mode survive a prompt. Impact: Design regions are the intent source here, so the next editor is told to put resets back into handlers, or could return to a reader per prompt. Fix: delete the stale reset sentences, or point them to the dispatch partial, and add one line to repl-session.cs on the session-long reader and what it preserves. Recurrence: state the reset rule only in repl-console-reader.dispatch.cs.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: changelog.md:43

Opportunity. The change fixes behavior users can see, but the Unreleased section of changelog.md has no entry. Trigger (produced): this branch does not touch changelog.md, while comparable user-visible fixes are listed under Fixed. Impact: release notes will omit that a REPL crash is gone, that cut text and insert mode now survive a prompt, and that Alt+. keeps empty and quoted arguments. Fix: add one REPL entry under Unreleased, Fixed, with the task number 655. Recurrence: none needed beyond the existing changelog convention.

## Reviewer summary

I reviewed task 655 at 9e0ee166d and found no correctness bugs. Three suggestions and one nit are open, so the walk needs a fix pass.

The change does what the card asks. Dispatch now owns the kind of the last command as a closed enum and clears transient state before each handler. The session keeps one reader, so cut text and insert mode survive a prompt. Alt+. uses CommandLineParser and quotes the inserted value when needed. I traced the five key sequences measured in the task 643 review through the new code, and each one now behaves correctly. The goal restatement matches the task, so I recorded no misread.

The open items are about evidence and records:
- M1: the recorded tests cover only 3 REPL files, although every editing handler changed.
- M2: four of the five measured key sequences have no regression test that checks the resulting text.
- M3: some Design regions still describe the old per-handler resets.
- M4: the changelog has no entry for these fixes.

I ran no build, tests or audit; this review rests on reading the diff, the surrounding code and the recorded results. I added a Review section to the kitchen's work.md and left it unstaged. The main remaining risk is a regression in an existing REPL test that nobody has recorded running against this change.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
