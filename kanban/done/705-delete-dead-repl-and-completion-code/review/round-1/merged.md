# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9127f09842c99f0339932934074b0e27567572d1..7dabe0446a00113af80628bdd244df8a02fd5b09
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
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/shell-completion.md:615

Opportunity (documentation drift). The EnableCompletion API reference still shows `string? appName = null` in the signature (line 615) and describes the parameter (line 620). documentation/user/reference/nuru-app-options.md:25 still lists `EnableCompletion(appName, Action<CompletionSourceRegistry>)`. Trigger (produced): a reader follows either page and passes an application name. Impact: the call no longer compiles, because this change removed the parameter from both overloads. Fix: delete the parameter from the signature and the parameter list in shell-completion.md, and change the table row to `EnableCompletion(Action<CompletionSourceRegistry>)`. Recurrence: search documentation/ for the parameter name when removing a public parameter.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:82

Opportunity. The commit is marked breaking and removes public API, but changelog.md has no entry for it under Unreleased / Changed. Earlier breaking removals in this release (685, 703, 704) each have one. Trigger (produced): a consumer upgrades and code using a removed member stops compiling. Impact: the changelog gives no notice or replacement. Two Unreleased rename lines also point to APIs that no longer exist: line 118 (`ReplSession.CurrentSession` → `CurrentReplSession`) and line 120 (the `IKeyBindingBuilder<TSelf>` parameters). Fix: add one BREAKING (705) entry covering the key binding builders and KeyBindingResult (use CustomKeyBindingProfile), the MultilineBuffer editing members with TotalLength, CurrentLine and GetFullText(string), ReplSession.CurrentReplSession, the twelve SyntaxColors constants, CompletionType.Custom, and the EnableCompletion appName parameter. Then remove the two stale rename items. Recurrence: a release check that requires a changelog change when a commit is marked breaking.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/nuru-app-builder-extensions.cs:14

Opportunity. The Design region still says "The application name defaults to the detected executable name at run time." Trigger (produced): anyone reading the region after this change. Impact: "defaults" implies the caller can override the name, but the appName parameter is gone and the generated code always takes the name from the process path. Fix: say the application name is always the executable name detected at run time. Recurrence: none needed beyond updating the Design region with the signature.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs:9

Opportunity. Removing TotalLength from the Design sentence left a broken list: "CursorToPosition, and GetFullText must agree". Trigger (produced): the edited comment itself. Impact: it reads as if an item is missing. Fix: write "CursorToPosition and GetFullText must agree". Recurrence: none needed.

## Reviewer summary

Round 1 reviewed task 705 at 7dabe0446. The deletions are correct and complete against the corrected RR-repl-17 list. A repo-wide search found no source, test, sample or tool code that still uses a removed member. EmptyShellCompletionProvider is kept because the generated fallback still emits it. InitializeMultilineFromSingleLine was already gone, and work.md says so. The implementer's restatement matches the task, so there is no misread to record.

Four findings are open, none of them a behavior bug. M1: two user reference pages still document the removed appName parameter. M2: the changelog has no entry for these breaking public API removals, and two of its Unreleased rename lines name APIs that no longer exist. M3 and M4 are small wording errors in Design regions.

I ran no build, tests or audit; I relied on the implementer's record: build passed, six targeted test files passed, audit passed with 47 checks. That record does not include a full test run, so CI has to cover the rest. I added a short Review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
