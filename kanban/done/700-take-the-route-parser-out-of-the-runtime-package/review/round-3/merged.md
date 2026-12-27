# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: b89c5205260373572a8895e2d2febe76d9c16a8a..0e04bc0aabccdf88524a33f2ed594b72314316e4
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:125

Opportunity (documentation drift). The changelog did not record the breaking removal of the public parser types. Fixed in 2ac12bb0c with a BREAKING entry for task 700 that names the removed types and the serializer change. Not touched by the round 2 fix pass.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/logging.md:206

Opportunity (documentation drift). Guides told app authors to call the parser that this change removed from the package. Fixed in 2ac12bb0c: the user guide dropped the parser section and sample, and the developer guides say their samples need the in-repo parsing project. Not touched by the round 2 fix pass.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/ci-tests/Directory.Build.props:54

Opportunity. The CI comments blamed timewarp-nuru for the CS0433 collision, and work.md did not say whether the task's stated result was reached. Fixed in 2ac12bb0c: the CI props and standalone runner comments name timewarp-nuru-parsing, and work.md Results says the broader goal is unmet and why.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/ci-tests/Directory.Build.props:286

Opportunity (recorded result did not cover the change). Fixed in 2ac12bb0c: work.md records the multi-mode run (2,440 passed, five skipped, zero failures) and the package inspection commands with their output.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs:16

Opportunity (stale comments that this change made false). Ten generator test files said the analyzers assembly shares parsing types with timewarp-nuru. Fixed in ebc1c5483: all ten now point to tests/ci-tests/Directory.Build.props for the multi-mode CS0433 conflict, so the reason is stated in one place. Nine also explain the reference filter as mirroring a consumer build. The search for the old wording under tests returns nothing.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs:14

Opportunity (stale comment, missed by the M5 list). Lines 14 and 19 still give CS0433 as the reason for leaving TimeWarp.Nuru.Analyzers out of the in-memory compilation's references. Since 83ba7d47b the runtime has no parsing types, so that reason no longer holds. Trigger (produced): someone reads the file to learn why the filter exists. Impact: small, because the comment names no wrong project and the filter is still correct. Fix: drop both CS0433 mentions and use the sentence the other files use, that the filter mirrors a consumer build, which loads the assembly as an analyzer only. Wontfix rationale: another fix and review round costs more than two out-of-date comments; correct them the next time this file changes. Recurrence: the shared pointer to the CI props that M5 introduced.

## Reviewer summary

Round 3 review of task 700 at 0e04bc0aa, covering the fix pass in ebc1c5483. No findings are open, so the review is done with accepted exceptions.

- M5 is fixed. All ten generator test files now point to tests/ci-tests/Directory.Build.props for the CS0433 reason, and that file names timewarp-nuru-parsing. Nine of them also give the correct reason for the reference filter; generator-80 no longer states one, which is fine.
- M1 to M4 stay fixed. The fix pass did not touch those places.
- M6 is a new nit, marked wontfix. Two comments in generator-78 still give CS0433 as the reason for leaving the analyzers assembly out of the test's references. The runtime no longer has parsing types, so that reason is out of date. The filter itself is correct and the comments name no wrong project, so I did not hold the walk for it.

The product changes in this fix pass are comments only. work.md records a clean build and passing runs of all ten files. I ran no build, test run or audit. A trial merge with the local master, which is 19 commits ahead, showed no conflicts.

The task's wider result, no type defined in two assemblies, is still only partly met. The analyzer and the parsing project both define the parsing types, so the Roslyn-hosted generator tests stay standalone. work.md says this.

I wrote review/disposition.md and added the review disposition to the Results in work.md. Both are unstaged for the host.
