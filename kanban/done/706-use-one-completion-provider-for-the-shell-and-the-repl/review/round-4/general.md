# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8079b1dc4550a47f8280fcd7d0bfcb1eab88b9ce..b0851dd7ce1f248418376d10e9df69b6083f2405
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab did not filter registered-source candidates by the word being typed. Fixed in 3be916f80: GetCandidates keeps only candidates that start with the current word, ignoring case. The file is unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL lost option completion at a position whose parameter has a registered source. Fixed in 3be916f80: the shared GetCompletions skips the registered-source lookup when the word at the cursor starts with `-`. The file is unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:108

Violation. An exception from a registered completion source ended the REPL session. Fixed in 3be916f80: lookup and enumeration run inside a try block, the failure is reported on stderr, and the typed line is kept. The file is unchanged since round 3.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/reference/nuru-app-options.md:148

Opportunity, documentation drift. The reference page said REPL completion ignores EnableCompletion sources. Fixed in 3be916f80. The merge only changed the EnableCompletion signature row on that page, to match task 705.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity. The changelog did not mention the breaking API change. Fixed in 3be916f80 with a BREAKING entry for 706. The merge kept that entry next to the one for 705.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Leftovers from merging the two providers. Fixed in 3be916f80: the duplicate TryGetParameterInfo override, the stale repl-emitter.cs reference and the blank lines in the test providers are gone. The merge brought none of them back.

### M7 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:110

Violation. The completion failure message was written onto the line being edited, and the line editor was not told that the screen had changed. Fixed in 8afac5099: the error starts on a new line, and Tab and Alt+= both adopt the new cursor position and redraw. The handler, the reader and their repl-43 tests are unchanged since round 3.

### M8 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:10

Opportunity. The Design region gave the resolution order without the exception for option words. Fixed in 8afac5099: it says that words starting with `-` go straight to the generated provider, and why. The file is unchanged since round 3.

## Reviewer notes

Reviewed the delta from 2103fa1d2 to b0851dd7c: the merge commit 47e8634f3 and the kitchen commits. I compared the merge with git's automatic merge to isolate the hand-made changes. In product files these are one hunk in repl-session.cs and two in changelog.md.

In repl-session.cs, RunAsync builds the session with shellCompletionProvider and does not restore the CurrentReplSession assignment that task 705 removed. GetConsoleReader still passes NuruApp.CompletionSourceRegistry, so the REPL keeps seeing registered sources. In changelog.md, a word-level comparison with master shows only the 706 entry added and replRouteProvider changed to shellCompletionProvider.

I also looked for conflicts git cannot flag. In source, tests, samples and tools, nothing uses IReplRouteProvider, CurrentReplSession, the key binding builders, CompletionType.Custom, the removed MultilineBuffer members, ReplTokenType.Command or the old EnableCompletion appName argument. SyntaxHighlighter combines both changes correctly: 705 removed the unused Command token, and command colouring still comes from IsKnownCommand. The files that hold the fixes for M1, M2, M3, M6, M7 and M8 are unchanged since round 3.

A stale CompletionType.Custom mention remains in completion-engine-architecture.md:521. It belongs to task 705's removal, is not part of this change, and is not raised as a finding.

The recorded results cover the build, the audit and five relevant test files after the merge. A trial merge with the current origin/master, which adds only kanban commits, was clean. No new findings. No targeted command was run.
