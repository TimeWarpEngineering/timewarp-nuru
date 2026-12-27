# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f4e47aa63b571240e2cd4198ad943a8273846ceb..116e8fe4a76f9adee995274ba683ff3e229e4b9d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. completion-28 now types `ship C` against a source that also returns `unrelated`, and asserts that value is not shown.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. completion-27 checks `deploy --v` through REPL Tab and through `__complete`.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:105

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. completion-27 throws part way through enumeration, then finishes and runs the command. How the message is drawn is a separate defect, M7.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80: nuru-app-options.md and custom-completion-sources.md now say the shell and REPL Tab use the same registered sources.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80: a BREAKING entry for 706 names IShellCompletionProvider, its word array and cursor index, and IsKnownCommand. The older rename entry now says `shellCompletionProvider`. Both survived the merge.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone.

### M7 — Severity: bug — Status: open

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The new failure message corrupts the line editor's display. GetCandidates calls Terminal.WriteErrorLine while the cursor is still on the input line, and neither caller learns that the screen changed. Trigger (produced by failure): a registered source throws, for example a Git or registry query that fails, when the user presses Tab or Alt+=. Impact, on a terminal that shows stderr: (1) With `deploy sta` and Tab, the message is glued to the input as `> deploy staCompletion failed: ...`. If the cursor is in the middle of the line, it overwrites the text after the cursor. (2) On a wrapped line, HandleTab returns DisplayedCandidates=false, so HandleTabCompletionAsync (repl-console-reader.cs:184) does not call AdoptPhysicalCursorAsNewSingleLineAnchor. RedrawLine then moves up by the old wrap offset and blanks rows that hold the message, so the user can lose the error. (3) With Alt+=, ShowPossibleCompletions returns false, so HandlePossibleCompletionsAsync (repl-console-reader.cs:196) does not redraw. The cursor sits on an empty row with no prompt or typed text until the next key that redraws. Fix: call Terminal.WriteLine() before the error message, as DisplayCandidates does, and make HandleTab and ShowPossibleCompletions report that output was written when a source fails, so both callers adopt the new anchor and redraw. Recurrence: a REPL test with a failing source on a wrapped line (WindowWidth 20) for Tab, and one for Alt+=, each asserting that the prompt and input are drawn again after the message. The current failing-source test checks only ErrorOutput and the executed command.

### M8 — Severity: nit — Status: open

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:8

Opportunity. The Design region still states the resolution order as parameter-name source, then type source, then the generated provider, with no exception. The M2 fix added one: a word that starts with `-` skips both registered sources, for the shell as well as the REPL. Trigger: reading the region, which is the file's statement of intent. Impact: the rule looks accidental, and a later edit could remove it. Fix: add one sentence saying that a word starting with `-` goes straight to the generated provider, so options still complete where a positional source is registered. Recurrence: none proposed; the behavior is covered by completion-27.

## Reviewer notes

Reviewed the delta since round 1: the fix commit 3be916f80, the merge 9c4829337 with its two hand-resolved product files (changelog.md and repl-session.cs), and the code they reach. That included TabCompletionHandler, DynamicCompletionHandler, the ReplConsoleReader Tab, Alt+= and redraw paths, WrappedLineLayout, the generated shell provider, the changed tests, the docs and the recorded results.

What holds: M1 to M6 are fixed, and M1 to M3 have tests that exercise the reported cases. The changed input in repl-43 is not a weakened check. The new prefix filter means the last word must match a candidate, and the line keeps its 25 characters and its expected cursor column. The merge passes the shell completion provider and the source registry through the reader factory from task 704, and repl-47 is identical to upstream. No stale references to the removed interface remain outside the changelog.

What does not hold: the M3 fix prints its error in the middle of the edited line and does not tell the reader to re-anchor or redraw (M7). The shared handler's Design region omits the new option rule (M8).

The recorded results cover the build, the audit, and repl-47 and completion-27 after the merge. The other touched test files were run before it. No targeted command was run; M7 comes from reading the redraw code.
