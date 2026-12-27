# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8e42a84bf758daa2850a7b1a5efdfa703884f89e..5919b8bb73df9d90399c9d9af287d42f062c71c1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:119

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry described the removed session and command lifetimes and a NURU056 case that no longer exists. Fixed in afb165aea: the entry now describes singletons built once under a lock and a scope per REPL command or isolated call for AddScoped services, and the session- and command-scoped sentences are gone. It now agrees with the removal entry at line 135.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' had no user left after the removal. Fixed in afb165aea: the line is deleted, a search of source/timewarp-nuru finds no remaining caller that needs it, and the recorded build passed.

## Reviewer summary

Round 2 review of task 727 at 5919b8bb7, covering the fix pass since round 1. Both findings are fixed, nothing new was found, and the disposition is clean.

M1: the Unreleased "Source-generated DI" entry in changelog.md no longer mentions session or command lifetimes, or the NURU056 case that went with them. It now says each singleton is built once under a lock, and each REPL command or isolated call gets its own scope for AddScoped services. M2: the unused DependencyInjection.Extensions global using is deleted, and a search of source/timewarp-nuru finds nothing that needs it.

I ran no build, tests or audit. The implementer recorded a passing build and an audit with 0 failures and 3 warnings after the fixes. No tests were rerun in the fix pass, which is reasonable for a changelog edit and a removed import. The five dependency injection and REPL test files were last recorded before origin/master was merged in, so CI is the check for the merged state. The branch was also 2 commits behind master when I started. I added the round 2 disposition to work.md.
