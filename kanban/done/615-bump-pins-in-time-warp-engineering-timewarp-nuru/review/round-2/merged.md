# Round 2 — merged findings
**Date:** 2026-12-07
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: changelog.md:62
- Description: Round 1: the Unreleased Dependencies bullet still listed TimeWarp.Contracts 2.0.0-beta.35 and TimeWarp.Mediator 15.0.0-beta.10 as the current pins, then appended a second current set for beta.37 and beta.11. After the pin bump the first claim was false.
- Suggestion: State one current set. Name TimeWarp.Contracts 2.0.0-beta.37, and TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11, and say Contracts beta.37 depends on Mediator beta.11. Leave the Amuru, Terminal, Build.Tasks, proof-pin, and Jaribu clauses.
- Source: general
- Disposition notes: Re-verified on the fix delta (`f7d2eed1`). Line 62 names that one set and the beta.37 → beta.11 dependency. The beta.35 / beta.10 sentence is gone. The other clauses are unchanged. `Directory.Packages.props` still pins Contracts 2.0.0-beta.37 and Mediator and Mediator.Generators 15.0.0-beta.11.

No new findings on the fix delta.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed under evidence/ for this review. None were viewed.
