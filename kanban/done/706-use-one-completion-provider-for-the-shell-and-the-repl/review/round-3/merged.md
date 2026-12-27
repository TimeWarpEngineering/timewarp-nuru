# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 116e8fe4a76f9adee995274ba683ff3e229e4b9d..2103fa1d2ea9a50bb59c81435e0cc5422110230b
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. The filter is unchanged in this round.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. completion-27 covers it through REPL Tab and `__complete`.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:108

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. How the message is drawn was tracked as M7.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80: nuru-app-options.md and custom-completion-sources.md say the shell and REPL Tab use the same registered sources.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80: a BREAKING entry for 706 names IShellCompletionProvider, its word array and cursor index, and IsKnownCommand.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The completion failure message was written onto the line being edited, and the line editor was not told that the screen had changed. Fixed in 8afac5099: GetCandidates writes a newline before the error and returns a DisplayedError flag. HandleTab and ShowPossibleCompletions pass the flag on, so HandleTabCompletionAsync and HandlePossibleCompletionsAsync adopt the new cursor position and redraw. Two repl-43 tests, one for Tab and one for Alt+=, use a throwing source on a wrapped line at width 20. They assert that the screen shows the whole error above the redrawn prompt and input, and that Enter returns the original text.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:10

Opportunity. The Design region gave the resolution order without the exception for option words. Fixed in 8afac5099: it now says that words starting with `-` go straight to the generated provider, so options still complete when a positional parameter has a registered source.

## Reviewer summary

Round 3 review of task 706 at 2103fa1d2. Both open findings from round 2 are fixed, there are no new findings, and the disposition is clean.

- M7 (bug): when a completion source throws, the error now starts on its own line, and the prompt and typed text are drawn again below it. This works for both Tab and Alt+=. Two new tests use a failing source on a wrapped line 20 columns wide and check the exact screen contents.
- M8 (nit): the shared handler's Design region now says that words starting with `-` go straight to the generated provider, and why.

The five wrapped-line layout tests moved unchanged into repl-43b, and the CI test glob picks that file up. The implementer's restatement matches the task, so there is no misread to record. The recorded results for this fix cover a clean build, a passing audit and passing runs of the five relevant test files. Master is 8 commits ahead with kanban changes only, and a trial merge was clean.

One limitation remains, and I did not raise it as a finding. If the cursor is on an upper row of a wrapped line when Tab is pressed, output starts on the next row, so leftover text from the old line can stay on screen. The candidate list already behaves this way; the error message now follows the same pattern. The typed input is not affected.

I reviewed by reading the code and the recorded results. I ran no build, tests, audit or targeted command. My only edit was the review disposition in work.md, left unstaged for the host.
