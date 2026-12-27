# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 116e8fe4a76f9adee995274ba683ff3e229e4b9d..2103fa1d2ea9a50bb59c81435e0cc5422110230b
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. The filter is unchanged in this round.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. completion-27 covers it through REPL Tab and `__complete`.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:108

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. How the message is drawn was tracked as M7.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80: nuru-app-options.md and custom-completion-sources.md say the shell and REPL Tab use the same registered sources.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80: a BREAKING entry for 706 names IShellCompletionProvider, its word array and cursor index, and IsKnownCommand.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone.

### M7 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The completion failure message was written onto the line being edited, and the line editor was not told that the screen had changed. Fixed in 8afac5099: GetCandidates writes a newline before the error and returns a DisplayedError flag. HandleTab and ShowPossibleCompletions pass the flag on, so HandleTabCompletionAsync and HandlePossibleCompletionsAsync adopt the new cursor position and redraw. Two repl-43 tests, one for Tab and one for Alt+=, use a throwing source on a wrapped line at width 20. They assert that the screen shows the whole error above the redrawn prompt and input, and that Enter returns the original text.

### M8 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:10

Opportunity. The Design region gave the resolution order without the exception for option words. Fixed in 8afac5099: it now says that words starting with `-` go straight to the generated provider, so options still complete when a positional parameter has a registered source.

## Reviewer notes

Reviewed the delta from 116e8fe4a to 2103fa1d2: the fix commit 8afac5099, the audit commit that only sets the executable bit on repl-43b, and the kitchen commits. I also read the code the fix reaches: TabCompletionHandler, the ReplConsoleReader Tab, Alt+=, Enter and redraw paths, and the ScrollingTerminal test helper.

M7 is fixed. The failure path writes a newline and then the error, and both callers now learn that output was written, reset the anchor and redraw. Successful single completions and cycling still report no output, so their redraw is unchanged. The new tests assert the exact screen for both keys. ScrollingTerminal now draws stderr text on its simulated screen, which makes the check stricter. M8 is fixed in the Design region.

The layout tests moved to repl-43b with their assertions unchanged. The CI glob includes the file, and both generated internals files grant it access. The recorded results cover the build, the audit and the five relevant test files after the fix.

One limitation is noted but not raised: with the cursor on an upper row of a wrapped line, output starts on the next row and can leave old text on screen. The candidate list already does this, and the card does not cover it. No new findings. No targeted command was run.
