# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7dabe0446a00113af80628bdd244df8a02fd5b09..da4d8ac633ffc0244082195c39248b1405c91886
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/shell-completion.md:615

Opportunity (documentation drift). The EnableCompletion references still documented the removed appName parameter. Fixed in 3ad4d0d60: shell-completion.md drops it from the signature and parameter list, and the nuru-app-options.md table row now shows EnableCompletion(Action<CompletionSourceRegistry>). Both match the overloads in nuru-app-builder-extensions.cs.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity. The changelog had no entry for the breaking public API removals, and two Unreleased rename items named APIs that no longer exist. Fixed in 3ad4d0d60: a BREAKING (705) entry covers the key binding builders and KeyBindingResult, the MultilineBuffer members, ReplSession.CurrentReplSession, the twelve SyntaxColors constants, CompletionType.Custom and the appName parameter. The CurrentReplSession and IKeyBindingBuilder<TSelf> rename items are removed.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/nuru-app-builder-extensions.cs:14

Opportunity. The Design region said the application name 'defaults to' the detected executable name, which implied an override. Fixed in 3ad4d0d60: it now says the name is always the executable name detected at run time.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs:9

Opportunity. The Design sentence had a broken list after TotalLength was removed. Fixed in 3ad4d0d60: it now reads 'CursorToPosition and GetFullText must agree'.

## Reviewer summary

Round 2 reviewed the fix delta for task 705 (47c6d4626..da4d8ac63). All four round 1 findings are fixed and there are no new findings, so the disposition is clean.

M1: both user reference pages now match the two EnableCompletion overloads. M2: the changelog has a BREAKING (705) entry that covers the removed public members, and the two stale rename items are gone. M3 and M4: both Design comments now read correctly.

A repo-wide search found no source, test, sample or tool code that uses the removed types and members I searched for. One 2025 design proposal (documentation/developer/design/completion/completion-engine-architecture.md:521) still mentions CompletionType.Custom in a code sketch. It is a dated historical document that this change did not touch, so I did not raise it.

I ran no build, tests or audit. The implementer recorded a passing build, repl-31b passing 5/5 and an audit with 47 checks and zero failures after the fixes. No full test run is recorded, so CI has to cover the rest. The branch was 5 commits behind master when I checked. I added the round 2 disposition to work.md and left it unstaged for the host.
