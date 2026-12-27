# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: b89c5205260373572a8895e2d2febe76d9c16a8a..0e04bc0aabccdf88524a33f2ed594b72314316e4
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: changelog.md:125

Opportunity (documentation drift). The changelog did not record the breaking removal of the public parser types. Fixed in 2ac12bb0c with a BREAKING entry for task 700 that names the removed types and the serializer change. Not touched by the round 2 fix pass.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/logging.md:206

Opportunity (documentation drift). Guides told app authors to call the parser that this change removed from the package. Fixed in 2ac12bb0c: the user guide dropped the parser section and sample, and the developer guides say their samples need the in-repo parsing project. Not touched by the round 2 fix pass.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/ci-tests/Directory.Build.props:54

Opportunity. The CI comments blamed timewarp-nuru for the CS0433 collision, and work.md did not say whether the task's stated result was reached. Fixed in 2ac12bb0c: the CI props and standalone runner comments name timewarp-nuru-parsing, and work.md Results says the broader goal is unmet and why.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/ci-tests/Directory.Build.props:286

Opportunity (recorded result did not cover the change). Fixed in 2ac12bb0c: work.md records the multi-mode run (2,440 passed, five skipped, zero failures) and the package inspection commands with their output.

### M5 — Severity: nit — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs:16

Opportunity (stale comments that this change made false). Ten generator test files said the analyzers assembly shares parsing types with timewarp-nuru. Fixed in ebc1c5483: all ten now point to tests/ci-tests/Directory.Build.props for the multi-mode CS0433 conflict, so the reason is stated in one place. Nine also explain the reference filter as mirroring a consumer build. The search for the old wording under tests returns nothing.

### M6 — Severity: nit — Status: wontfix

- Location: tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs:14

Opportunity (stale comment, missed by the M5 list). Lines 14 and 19 still give CS0433 as the reason for leaving TimeWarp.Nuru.Analyzers out of the in-memory compilation's references. Since 83ba7d47b the runtime has no parsing types, so that reason no longer holds. Trigger (produced): someone reads the file to learn why the filter exists. Impact: small, because the comment names no wrong project and the filter is still correct. Fix: drop both CS0433 mentions and use the sentence the other files use, that the filter mirrors a consumer build, which loads the assembly as an analyzer only. Wontfix rationale: another fix and review round costs more than two out-of-date comments; correct them the next time this file changes. Recurrence: the shared pointer to the CI props that M5 introduced.

## Reviewer notes

Reviewed the fix delta b89c52052..0e04bc0aa, mainly ebc1c5483, against M5, the task and the implementer restatement. Outside the kitchen it touches ten generator test files, and every changed line is a comment.

M5: I checked each of the ten files. Each pointer leads to the CI props, which name timewarp-nuru-parsing as the other assembly. The nine files that explain the reference filter do contain that filter, and each of the ten is guarded by #if !JARIBU_MULTI and listed in the standalone runner, so the comments match the code.

I searched the repository for other CS0433 mentions. Generator-42, 73 and 81 only say the multi-mode assembly excludes them, which is still true. Generator-78 still uses CS0433 to explain its reference filter, which this change made out of date. The only shared Compile Include left is in the analyzers project, which confirms it. That is M6, a wontfix nit.

The recorded results cover the delta: a clean build, all ten files run with counts, and an audit with zero failures. The round 1 misread is already under Learnings, and I found no new one. No check was weakened or silenced. A read-only trial merge with the local master had no conflicts.
