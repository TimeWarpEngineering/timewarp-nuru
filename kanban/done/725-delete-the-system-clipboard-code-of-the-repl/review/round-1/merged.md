# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 125ea902a6b75d0cbb2d7ee26c6bd797d9229e0f..a5dcc1801fbe8c4eaf35f0c709b7916ce254afb6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:83

Opportunity. The changelog does not record this breaking change. Trigger (produced): a user upgrades and presses Ctrl+V, expects Ctrl+C or Ctrl+X to fill the system clipboard, or has a key binding JSON file that names `Paste`. `KeyBindingConfigLoader.EnsureKnownAction` now throws `Unknown key binding action 'Paste'` for that file. Impact: the release notes give no reason and no replacement, although the REPL API removals in tasks 705 and 706 are listed as BREAKING under `## [Unreleased]`. Fix: add one BREAKING entry under `### Changed` for task 725. Say that the `Paste` action and the Ctrl+V bindings are gone, that cut and copy save only to the REPL kill ring (insert with Ctrl+Y), that system paste uses the terminal's shortcut, and that `Paste` must be removed from custom key binding JSON. Recurrence: none proposed; whether a change needs a changelog entry is a judgment call.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/multiline-buffer.cs:64

Opportunity (deletion). `MultilineBuffer.InsertText` and its private helper `InsertSegment` have no production caller after this change. Trigger (produced): the deleted `HandlePasteAsync` was the only caller; a search of the org's master worktrees finds only that call and the tests in repl-31 and repl-31b. Impact: a public method that existed for clipboard paste stays as dead API, kept alive only by its own tests. Task 705 already removed the other unused `MultilineBuffer` editing methods. Fix: delete `InsertText` and `InsertSegment`, and drop `InsertText` from the Design region. Delete the `InsertText` tests and the matching Design text in `repl-31-multiline-buffer.cs`. Build the text with `SetText` in `repl-31b-multiline-buffer-editing.cs:34`. Keep CRLF, LF and bare CR coverage through `SetText`, which still uses `SplitLines`. Name the removed method in the M1 changelog entry. Recurrence: an audit check for public members that only tests reference (proposed, does not exist).

## Reviewer summary

Round 1 found no bugs in the clipboard removal. Two suggestions are open, so the walk needs a fix pass.

The change deletes the OS clipboard code, the `Paste` action and the Ctrl+V binding in all four built-in profiles. Cut and copy now save to the REPL kill ring, and Ctrl+Y (`Yank`) is bound in all four profiles to insert that text. `TimeWarp.Nuru` keeps Amuru, which `capability-search.cs` still uses, as the card decided. The goal restatement matches the task, so there is no misread to record.

Open findings:
- M1: `changelog.md` does not mention this breaking change. A key binding config that names `Paste` now fails to load with an unknown-action error.
- M2: `MultilineBuffer.InsertText` lost its only production caller when paste was deleted. Only tests call it now.

I ran no build, tests or audit. The implementer recorded a passing build, 4 of 4 and 8 of 8 tests in the two affected REPL test files, and an audit with 48 checks passed, 0 failures and 2 warnings. That record does not include a full test run, so CI has to cover the rest. A trial merge with `origin/master` reported no conflicts.

I added the round 1 status to `## Results` in `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
