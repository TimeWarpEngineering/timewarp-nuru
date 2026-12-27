# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9127f09842c99f0339932934074b0e27567572d1..7dabe0446a00113af80628bdd244df8a02fd5b09
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/user/features/shell-completion.md:615

Opportunity (documentation drift). The EnableCompletion API reference still shows `string? appName = null` in the signature (line 615) and describes the parameter (line 620). documentation/user/reference/nuru-app-options.md:25 still lists `EnableCompletion(appName, Action<CompletionSourceRegistry>)`. Trigger (produced): a reader follows either page and passes an application name. Impact: the call no longer compiles, because this change removed the parameter from both overloads. Fix: delete the parameter from the signature and the parameter list in shell-completion.md, and change the table row to `EnableCompletion(Action<CompletionSourceRegistry>)`. Recurrence: search documentation/ for the parameter name when removing a public parameter.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:82

Opportunity. The commit is marked breaking and removes public API, but changelog.md has no entry for it under Unreleased / Changed. Earlier breaking removals in this release (685, 703, 704) each have one. Trigger (produced): a consumer upgrades and code using a removed member stops compiling. Impact: the changelog gives no notice or replacement. Two Unreleased rename lines also point to APIs that no longer exist: line 118 (`ReplSession.CurrentSession` → `CurrentReplSession`) and line 120 (the `IKeyBindingBuilder<TSelf>` parameters). Fix: add one BREAKING (705) entry covering the key binding builders and KeyBindingResult (use CustomKeyBindingProfile), the MultilineBuffer editing members with TotalLength, CurrentLine and GetFullText(string), ReplSession.CurrentReplSession, the twelve SyntaxColors constants, CompletionType.Custom, and the EnableCompletion appName parameter. Then remove the two stale rename items. Recurrence: a release check that requires a changelog change when a commit is marked breaking.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru/completion/nuru-app-builder-extensions.cs:14

Opportunity. The Design region still says "The application name defaults to the detected executable name at run time." Trigger (produced): anyone reading the region after this change. Impact: "defaults" implies the caller can override the name, but the appName parameter is gone and the generated code always takes the name from the process path. Fix: say the application name is always the executable name detected at run time. Recurrence: none needed beyond updating the Design region with the signature.

### M4 — Severity: nit — Status: open

- Location: tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs:9

Opportunity. Removing TotalLength from the Design sentence left a broken list: "CursorToPosition, and GetFullText must agree". Trigger (produced): the edited comment itself. Impact: it reads as if an item is missing. Fix: write "CursorToPosition and GetFullText must agree". Recurrence: none needed.

## Reviewer notes

Reviewed the full diff from the merge base to 7dabe0446 (source, tests and kitchen) against task.md, the implementer restatement and the corrected claim in task 643's challenge/drift-1/rr-repl-17.md. The restatement matches the task.

Correctness: a repo-wide search for the removed names found no remaining use in source, tests, samples, skills or tools. The remaining hits are changelog and documentation text, old workspace reports, and the separate HandleClearScreenAsync method. The highlighter still colors recognized commands through SyntaxColors.CommandColor outside the removed switch arm. RunAsync still disposes its local session and releases REPL cancellation. MultilineBuffer keeps every member the reader calls. DispatchEnableCompletion in the generator takes no arguments, so dropping appName does not affect emitted code, and no call site in the repo passes an application name. EmptyShellCompletionProvider is still emitted as the fallback and is kept.

Tests: the removed tests only exercised deleted API. The mixed tests keep their cursor assertions, now measured against GetFullText().Length, so no check was weakened. Dropping the IKeyBindingBuilder exclusion in generator-83 makes that coverage check stricter. The test counts in the three edited REPL files that I counted (12, 15 and 5) match the recorded results.

Other org repos: a search of sibling master worktrees found only a comment in timewarp-terminal that mentions SyntaxColors.CommandColor, which still exists.

The dated 2025 design document completion-engine-architecture.md still shows CompletionType.Custom in a sample. I left it out of the findings because it is a historical proposal.

Conclusion: the code change is sound. Open items are documentation drift (M1), the missing changelog entry (M2) and two wording nits (M3, M4). No targeted command, build, test or audit was run.
