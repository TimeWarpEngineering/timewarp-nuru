# Round 1 — merged findings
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
- Description: The Unreleased **Dependencies** bullet still lists TimeWarp.Contracts 2.0.0-beta.35 and says Contracts beta.35 still depends on TimeWarp.Mediator 15.0.0-beta.10, already pinned (606). The same bullet then says TimeWarp.Contracts 2.0.0-beta.37 with TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11 (615). After this change the first claim is false. `Directory.Packages.props` has only the beta.37 and beta.11 pins. Earlier pin bumps rewrote the current versions in this sentence; this one appended a second current state. Those notes are what ships with 4.0.0-beta.21.
- Suggestion: Make the bullet state one current set. Name TimeWarp.Contracts 2.0.0-beta.37, and TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11, and say Contracts beta.37 depends on Mediator beta.11. Remove the beta.35 / beta.10 "already pinned" claim from this bullet. Leave the Amuru, Terminal, Build.Tasks, proof-pin, and Jaribu clauses as they are.
- Source: general
- Disposition notes: Fixed in fix pass 2. The Dependencies bullet now names one current set: TimeWarp.Contracts 2.0.0-beta.37 and TimeWarp.Mediator / TimeWarp.Mediator.Generators 15.0.0-beta.11, with Contracts beta.37 depending on Mediator beta.11 (606, 615). The beta.35 / beta.10 claim and the appended (615) sentence are gone; the Amuru, Terminal, Build.Tasks, proof-pin, and Jaribu clauses are unchanged.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed under evidence/ for this review. None were viewed.
