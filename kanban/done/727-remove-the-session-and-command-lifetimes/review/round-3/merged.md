# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 57f4efd8aba7be04ec0a3ef9d494c11884541f29..dc1d7ab8ff9c6780e0a42b4a613418373f9932d5
- Round: 3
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

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry described the removed session and command lifetimes and a NURU056 case that no longer exists. Fixed in afb165aea and still fixed at dc1d7ab8f: the entry describes singletons built once under a lock and a scope per REPL command or isolated call for AddScoped services, which agrees with the removal entry, now at line 136.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' had no user left after the removal. Fixed in afb165aea and still fixed at dc1d7ab8f: the line is deleted, no source in timewarp-nuru needs it, and the build recorded on resume passed.

## Reviewer summary

Round 3 review of task 727 at dc1d7ab8f, covering the changes since round 2. No findings are open and the disposition stays clean.

Outside the kanban folder, the only change since round 2 is in changelog.md: the entry announcing the removed session and command lifetimes moved below the 708 entry, with its text unchanged. The point was to avoid a conflict with task 711's DevCli entry. It worked: a trial merge with the local origin/master (88a456771) has no conflicts, and the 711, 708 and 727 entries each appear once in the Removed section. Nothing in the merged tree still uses the removed APIs. Both earlier fixes, M1 and M2, are still in place.

I ran no build, tests or audit. The implementer recorded, for this resume, a clean build, 24 passing tests across the five affected files, and an audit with 48 checks passed and 0 failures. Those runs were on the branch before merging current master. Master has since gained DevCli and build changes, so CI on the pull request is the check for the combined state. I added the round 3 disposition to work.md.
