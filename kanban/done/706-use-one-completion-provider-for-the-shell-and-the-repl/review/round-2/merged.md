# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f4e47aa63b571240e2cd4198ad943a8273846ceb..116e8fe4a76f9adee995274ba683ff3e229e4b9d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. completion-28 now types `ship C` against a source that also returns `unrelated`, and asserts that value is not shown.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. completion-27 checks `deploy --v` through REPL Tab and through `__complete`.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:105

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. completion-27 throws part way through enumeration, then finishes and runs the command. How the message is drawn is a separate defect, M7.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80: nuru-app-options.md and custom-completion-sources.md now say the shell and REPL Tab use the same registered sources.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80: a BREAKING entry for 706 names IShellCompletionProvider, its word array and cursor index, and IsKnownCommand. The older rename entry now says `shellCompletionProvider`. Both survived the merge.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The new failure message corrupts the line editor's display. GetCandidates calls Terminal.WriteErrorLine while the cursor is still on the input line, and neither caller learns that the screen changed. Trigger (produced by failure): a registered source throws, for example a Git or registry query that fails, when the user presses Tab or Alt+=. Impact, on a terminal that shows stderr: (1) With `deploy sta` and Tab, the message is glued to the input as `> deploy staCompletion failed: ...`. If the cursor is in the middle of the line, it overwrites the text after the cursor. (2) On a wrapped line, HandleTab returns DisplayedCandidates=false, so HandleTabCompletionAsync (repl-console-reader.cs:184) does not call AdoptPhysicalCursorAsNewSingleLineAnchor. RedrawLine then moves up by the old wrap offset and blanks rows that hold the message, so the user can lose the error. (3) With Alt+=, ShowPossibleCompletions returns false, so HandlePossibleCompletionsAsync (repl-console-reader.cs:196) does not redraw. The cursor sits on an empty row with no prompt or typed text until the next key that redraws. Fix: call Terminal.WriteLine() before the error message, as DisplayCandidates does, and make HandleTab and ShowPossibleCompletions report that output was written when a source fails, so both callers adopt the new anchor and redraw. Recurrence: a REPL test with a failing source on a wrapped line (WindowWidth 20) for Tab, and one for Alt+=, each asserting that the prompt and input are drawn again after the message. The current failing-source test checks only ErrorOutput and the executed command.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:8

Opportunity. The Design region still states the resolution order as parameter-name source, then type source, then the generated provider, with no exception. The M2 fix added one: a word that starts with `-` skips both registered sources, for the shell as well as the REPL. Trigger: reading the region, which is the file's statement of intent. Impact: the rule looks accidental, and a later edit could remove it. Fix: add one sentence saying that a word starting with `-` goes straight to the generated provider, so options still complete where a positional source is registered. Recurrence: none proposed; the behavior is covered by completion-27.

## Reviewer summary

Round 2 review of task 706 at 116e8fe4a. The delta is the fix commit 3be916f80 and the merge of origin/master in 9c4829337. All six round 1 findings are fixed. The review found one new bug and one new nit, both in code the fix pass wrote, so another fix pass is needed.

- M7 (bug): when a completion source throws, the new "Completion failed" message is written onto the line being edited without telling the line editor that the screen changed. On a normal line the message is glued to the typed text. On a wrapped line the redraw erases part or all of the message. After Alt+= the prompt and the typed text do not come back until the next key press. The typed text itself is kept.
- M8 (nit): the Design region of the shared handler does not mention the new rule that option words skip registered sources.

The merge is sound. The shared GetConsoleReader from task 704 now passes the shell completion provider and the app's source registry. The breaking-change entries of both tasks are kept, and repl-47 matches upstream exactly. No code, sample or test still uses IReplRouteProvider. Master is 3 commits ahead, with kanban files only.

The implementer's restatement matches the task, so there is no misread to record. The recorded results cover a clean build and audit after the merge, plus reruns of repl-47 and completion-27. The other touched test files were run before the merge, so CI has to confirm them on the merged tree.

I found these by reading the code. I ran no build, tests, audit or targeted command, and I wrote nothing in the worktree. The review disposition in Results waits for a round with no open findings.

## Reviewer detail

fix pass needed for open findings M7, M8
