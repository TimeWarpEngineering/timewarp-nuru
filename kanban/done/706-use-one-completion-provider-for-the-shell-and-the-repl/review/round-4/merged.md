# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8079b1dc4550a47f8280fcd7d0bfcb1eab88b9ce..b0851dd7ce1f248418376d10e9df69b6083f2405
- Round: 4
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

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. The file is unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. The file is unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:108

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. The file is unchanged since round 3.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80. The merge only changed the EnableCompletion signature row on that page, to match task 705.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80 with a BREAKING entry for 706. The merge kept that entry next to the one for 705.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone. The merge brought none of them back.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The completion failure message was written onto the line being edited, and the line editor was not told that the screen had changed. Fixed in 8afac5099: the error starts on a new line, and Tab and Alt+= both adopt the new cursor position and redraw. The handler, the reader and their repl-43 tests are unchanged since round 3.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:10

Opportunity. The Design region gave the resolution order without the exception for option words. Fixed in 8afac5099: it says that words starting with `-` go straight to the generated provider, and why. The file is unchanged since round 3.

## Reviewer summary

Round 4 review of task 706 at b0851dd7c. There are no new findings, all eight earlier findings are fixed, and the disposition is clean.

The only product change since round 3 is the merge of origin/master (8079b1dc4, which includes task 705's dead-code removal). It had two product conflicts, and both are resolved correctly:
- repl-session.cs: RunAsync passes the shared shell completion provider and does not bring back CurrentReplSession, which 705 deleted. The console reader still receives the app's registered completion sources.
- changelog.md: both breaking-change entries are kept. The renamed-parameter list drops the builder interface 705 removed and names shellCompletionProvider for ReplSession.RunAsync and the ReplConsoleReader constructor.

I searched source, tests, samples and tools for the main names either side removed and found no leftover uses. No conflict markers remain. Origin/master has since gained two kanban-only commits, and a trial merge with them was clean.

The implementer's restatement matches the task, so there is no misread to record. The recorded results for this pass cover a passing build, a passing audit and five passing test files for the session, cancellation, highlighting and completion.

CI has not confirmed this merge yet. The red CI result that led to this round was the merge conflict, according to the walk's session note. PR 531 was at 47e8634f3 with no check results when I looked, so CI still needs to run green before merging.

One stale line is outside this task: documentation/developer/design/completion/completion-engine-architecture.md:521 still mentions CompletionType.Custom, which 705 removed.

I reviewed by reading the code and the recorded results. I ran no build, tests, audit or targeted command. My only edit was the review disposition in work.md, left unstaged for the host.
