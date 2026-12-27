# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a07e82bf83877279f46efec9ca83f7a358ad8ee0..05b39175f751562e20ba589614fb57ce338cbfc3
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-parsing/parsing/parser/parser.segments.cs:129

Violation in round 1: ParseParameter raised UnbalancedBracesError (NURU_P002) for balanced patterns with an unexpected token, such as 'greet {first name}'. Fixed in 4a14bf234: HasClosingBraceBeforeNextParameter looks ahead from the current token. If a RightBrace comes before the next LeftBrace or the end of input, Consume reports UnexpectedTokenError (NURU_P006) at the bad token; otherwise UnbalancedBracesError is raised. Recurrence: parser-12 now asserts the exact error for 'greet {first name}', 'deploy {env {tag}' and 'deploy {env --force'.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/service-extraction-result.cs:34

Opportunity in round 1: deleting ExtractFromChain left ServiceExtractionResult.Merge without a caller. Fixed in 4a14bf234: Merge and its Design line are deleted. No '.Merge(' call exists in source, tests, tools or benchmarks, and EquatableArray.AddRange still has other callers.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity in round 1: the changelog did not mention the consumer-visible changes. Fixed in 4a14bf234: Unreleased now has Changed entries for NURU_I001 on RunReplAsync and for NURU_P002 replacing NURU_P006 on a missing brace, and a Removed entry for NURU_P003, InvalidOptionFormatError and CompiledRoute.RepeatedOptions. The entries match the code.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/posts/presentations/presentation-source-generator-architecture.md:78

Opportunity in round 1, documentation drift: the presentation tree listed the deleted map-locator.cs. Fixed in 4a14bf234: the line is gone and run-async-locator.cs is described as finding RunAsync() and RunReplAsync() calls. The 2026-01-16 presentation had the same stale tree and now lists exactly the five remaining locators. No reference to a deleted locator file is left outside kanban.

## Reviewer summary

Round 2 review of task 701 at 05b39175f: all four round 1 findings are fixed, and the fix commit 4a14bf234 adds no new ones.

- M1: a parameter with an unexpected token but a closing brace reports NURU_P006 at that token again. NURU_P002 is raised only when no closing brace comes before the next opening brace or the end of the pattern. New parser-12 tests cover both cases.
- M2: `ServiceExtractionResult.Merge` and its design note are deleted, and nothing else called it.
- M3: the changelog now lists the NURU_I001 and NURU_P002 changes, and the removal of NURU_P003 and the two public members.
- M4: the architecture presentation no longer lists the deleted locator. The second presentation with the same stale tree was corrected too.

I reviewed by reading the diff, the surrounding code and the recorded results. I ran no build, tests, audit or targeted command. The implementer records a clean build, parser-12 (32 tests) and generator-72b (10 tests) passing, and an audit with no failures. No full suite run is recorded, so CI has to cover that. The branch was 8 commits behind master in the local, unfetched check.

I added the review disposition (clean) to `## Results` in work.md and left it unstaged for the host.
