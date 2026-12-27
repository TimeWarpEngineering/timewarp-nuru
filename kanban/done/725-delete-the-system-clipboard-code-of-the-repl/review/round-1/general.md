# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 125ea902a6b75d0cbb2d7ee26c6bd797d9229e0f..a5dcc1801fbe8c4eaf35f0c709b7916ce254afb6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: changelog.md:83

Opportunity. The changelog does not record this breaking change. Trigger (produced): a user upgrades and presses Ctrl+V, expects Ctrl+C or Ctrl+X to fill the system clipboard, or has a key binding JSON file that names `Paste`. `KeyBindingConfigLoader.EnsureKnownAction` now throws `Unknown key binding action 'Paste'` for that file. Impact: the release notes give no reason and no replacement, although the REPL API removals in tasks 705 and 706 are listed as BREAKING under `## [Unreleased]`. Fix: add one BREAKING entry under `### Changed` for task 725. Say that the `Paste` action and the Ctrl+V bindings are gone, that cut and copy save only to the REPL kill ring (insert with Ctrl+Y), that system paste uses the terminal's shortcut, and that `Paste` must be removed from custom key binding JSON. Recurrence: none proposed; whether a change needs a changelog entry is a judgment call.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/repl/input/multiline-buffer.cs:64

Opportunity (deletion). `MultilineBuffer.InsertText` and its private helper `InsertSegment` have no production caller after this change. Trigger (produced): the deleted `HandlePasteAsync` was the only caller; a search of the org's master worktrees finds only that call and the tests in repl-31 and repl-31b. Impact: a public method that existed for clipboard paste stays as dead API, kept alive only by its own tests. Task 705 already removed the other unused `MultilineBuffer` editing methods. Fix: delete `InsertText` and `InsertSegment`, and drop `InsertText` from the Design region. Delete the `InsertText` tests and the matching Design text in `repl-31-multiline-buffer.cs`. Build the text with `SetText` in `repl-31b-multiline-buffer-editing.cs:34`. Keep CRLF, LF and bare CR coverage through `SetText`, which still uses `SplitLines`. Name the removed method in the M1 changelog entry. Recurrence: an audit check for public members that only tests reference (proposed, does not exist).

## Reviewer notes

Reviewed the full diff from the merge base to a5dcc1801, plus the code it reaches: selection, kill ring, yank, command dispatch, the multiline buffer, the key binding catalog, registry and config loader, capability search, the docs and the tests.

Correctness: copy saves the selection to the kill ring and leaves the input unchanged. Cut saves it and then uses `HandleDeleteSelectionAsync`, which keeps the undo step, the clamped bounds and the redraw. Cut with no selection still does nothing, and Ctrl+C with no selection still cancels the line. `Yank` is on Ctrl+Y in all four profiles, so cut and copied text can always be inserted. No `Paste` handler, binding or registration is left in source.

Scope: the Amuru reference stays, and `capability-search.cs` uses it, as the card decided. The migration guide now gives that reason. The goal restatement matches the task.

Tests: the old paste tests were removed because the feature is gone, not to hide a failure. New tests cover cut, copy, multiline yank and Ctrl+V being unbound in every profile. The action count went from 67 to 66 because `Paste` was removed. The suppression baseline only lost the entry for the deleted file.

Record: `## Results` and `### How to validate` cover the build, the two affected test files and the audit. They do not include a full test run, which is left to CI.

Conclusion: no bugs. Two suggestions are open: the missing changelog entry (M1) and the `InsertText` method this change orphans (M2).
