# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0c3c32563f5fdadb91ecf1e280e5fef1d0b35360..f4e47aa63b571240e2cd4198ad943a8273846ceb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. REPL Tab does not filter registered-source candidates by the word being typed. ICompletionSource implementations return every value (the sample, the docs examples and the built-in EnumCompletionSource all ignore the context). The bash and PowerShell templates filter by prefix after `__complete`, and the generated provider filters its own candidates, but GetCandidates only drops empty values. Trigger (produced): in samples/fluent/11-completion/fluent-completion.cs with -i, type `deploy d` and press Tab. All five environments are listed, and the next Tab replaces `d` with `production`. `deploy prod` never completes as a single match. Impact: Tab replaces the user's text with a value that does not match it. A type that also has a source registered (RegisterForType with EnumCompletionSource) loses the prefix filtering the REPL had before this change. Fix: in GetCandidates, keep only candidates whose Value starts with the current word (args[^1] when there is no trailing space), using OrdinalIgnoreCase like the generated provider. Recurrence: a REPL test whose source returns matching and non-matching values for a partial word. The current `ship c` test uses only values that start with `c`, so it cannot catch this.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/completion/dynamic-completion-handler.cs:97

Violation. The REPL loses option completion at a position whose parameter has a registered source. TryGetParameterInfo matches on position only, so a word that starts with `-` counts as the parameter value, and the registered source replaces the generated candidates. Trigger (produced): in the completion sample (`deploy {env} --version {tag}`) with -i, type `deploy --v` and press Tab. Before this change the REPL offered `--version`. Now it returns the environment names, and once M1 is fixed it would return nothing. The shell path already behaved this way; this change brings it to the REPL. Impact: a REPL regression for any route that has options and a registered positional source. Fix: in the shared GetCompletions, skip the registered-source lookup when the word at the cursor starts with `-`, and use the generated candidates, so both paths complete options. Recurrence: one test that checks `deploy --v` through REPL Tab and through `__complete` with an env source registered.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/input/tab-completion-handler.cs:98

Violation. An exception from a registered completion source ends the REPL session. Tab previously ran only generated static code; it now runs user code, and nothing between HandleTab and ReplSession catches its exceptions. Trigger (produced by failure): a source that does I/O, such as the Git or registry query described in custom-completion-sources.md, throws when the user presses Tab. An InvalidOperationException reaches the catch at repl-session.cs:241, which prints `interactive input is unavailable (console input is redirected or absent)` and exits with 1. Any other exception leaves ReplSession.RunAsync. Impact: the session and the typed line are lost, sometimes with a false message. This breaks the ReplSession Design rule that a user exception cannot tear down the interactive session. Fix: catch exceptions around the DynamicCompletionHandler call in GetCandidates (including enumeration of the results), report the message on stderr or through the logger, and return no candidates so the line stays editable. Recurrence: a REPL test with a source that throws InvalidOperationException, asserting that the next command still runs.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/reference/nuru-app-options.md:155

Opportunity, documentation drift. This page says there are two distinct completion systems (line 148), that `EnableCompletion` configures shell completion sources, and that REPL completion uses route metadata automatically (line 155). Line 121 also says the sources are for shell tab-completion. Trigger (produced): a reader follows the page after this change. Impact: the page states the opposite of the behavior this task adds. Fix: say that sources registered with EnableCompletion serve both shell completion and REPL Tab, keep the table only for how each one is invoked, and add a sentence to custom-completion-sources.md that the REPL uses the same sources. Recurrence: none proposed; this is prose.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:82

Opportunity. The Unreleased changelog has no entry for this change, although comparable breaking and behavior changes there are listed with their task ids. Public API changed: IReplRouteProvider is removed, the ReplConsoleReader constructor and ReplSession.RunAsync now take IShellCompletionProvider, and IShellCompletionProvider gains IsKnownCommand. REPL Tab also now uses registered sources. The Unreleased entry at line 120 tells readers that the `routeProvider` parameter of those two members became `replRouteProvider`, a name that no longer exists. Trigger (produced): an upgrade to the next beta by a consumer that uses these types. Impact: the break is undocumented and an existing entry is wrong. Fix: add a BREAKING entry for 706 that names the replacement interface and its word-array and cursor-index arguments, mention the REPL behavior, and correct the name on line 120 to `shellCompletionProvider`. Recurrence: none proposed.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/ishell-completion-provider.cs:36

Opportunity. Small leftovers from the merge of the two providers. (1) EmptyShellCompletionProvider.TryGetParameterInfo repeats the new default interface body exactly; delete the override. (2) The Open Question at source/timewarp-nuru/completion/completion/sources/enum-completion-source.cs:18 still names repl-emitter.cs as an emitter of enum candidates; that code is deleted, so name only completion-emitter.cs. (3) Removing GetCommandPrefixes left a blank line right after the opening brace of the fake providers in repl-40, repl-43 (PrefixSRouteProvider), repl-46 and repl-47; delete those lines. Trigger: reading the files. Impact: a duplicated fact and a stale reference. Recurrence: none proposed.

## Reviewer summary

Round 1 review of task 706 at f4e47aa6. The structural goal is met. The second emitted provider and IReplRouteProvider are gone. REPL Tab and `__complete` now resolve candidates through the same generated provider and DynamicCompletionHandler.GetCompletions. Direct RunReplAsync sets up the source registry. The implementer's restatement matches the task, so there is no misread to record.

The fix pass is needed because REPL Tab now runs user-written completion sources without handling what they return or throw:
- M1 (bug): candidates from a registered source are not filtered by the partial word. In the completion sample, `deploy d` then Tab offers all five environments and cycles to `production` first.
- M2 (bug): option completion is lost at a position whose parameter has a registered source. `deploy --v` no longer completes to `--version` in the REPL.
- M3 (bug): an exception from a source ends the REPL session. An InvalidOperationException is also misreported as unavailable console input.
- M4 (suggestion): a user reference page still says REPL completion ignores EnableCompletion sources.
- M5 (suggestion): the changelog does not mention the breaking API removal.
- M6 (nit): small leftovers.

I found these by reading the code. I ran no build, tests, audit or targeted command. The recorded results cover the build, the serial test run and the touched test files. The new REPL tests miss M1 because every candidate they use matches the typed prefix. Master is 4 commits ahead, with kanban files only. I wrote nothing in the worktree; the review disposition in Results waits for a round with no open findings.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
