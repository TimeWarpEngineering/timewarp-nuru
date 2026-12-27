# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a07e82bf83877279f46efec9ca83f7a358ad8ee0..05b39175f751562e20ba589614fb57ce338cbfc3
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-parsing/parsing/parser/parser.segments.cs:129

Violation in round 1: ParseParameter raised UnbalancedBracesError (NURU_P002) for balanced patterns with an unexpected token, such as 'greet {first name}'. Fixed in 4a14bf234: HasClosingBraceBeforeNextParameter looks ahead from the current token. If a RightBrace comes before the next LeftBrace or the end of input, Consume reports UnexpectedTokenError (NURU_P006) at the bad token; otherwise UnbalancedBracesError is raised. Recurrence: parser-12 now asserts the exact error for 'greet {first name}', 'deploy {env {tag}' and 'deploy {env --force'.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/models/service-extraction-result.cs:34

Opportunity in round 1: deleting ExtractFromChain left ServiceExtractionResult.Merge without a caller. Fixed in 4a14bf234: Merge and its Design line are deleted. No '.Merge(' call exists in source, tests, tools or benchmarks, and EquatableArray.AddRange still has other callers.

### M3 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity in round 1: the changelog did not mention the consumer-visible changes. Fixed in 4a14bf234: Unreleased now has Changed entries for NURU_I001 on RunReplAsync and for NURU_P002 replacing NURU_P006 on a missing brace, and a Removed entry for NURU_P003, InvalidOptionFormatError and CompiledRoute.RepeatedOptions. The entries match the code.

### M4 — Severity: nit — Status: fixed

- Location: documentation/posts/presentations/presentation-source-generator-architecture.md:78

Opportunity in round 1, documentation drift: the presentation tree listed the deleted map-locator.cs. Fixed in 4a14bf234: the line is gone and run-async-locator.cs is described as finding RunAsync() and RunReplAsync() calls. The 2026-01-16 presentation had the same stale tree and now lists exactly the five remaining locators. No reference to a deleted locator file is left outside kanban.

## Reviewer notes

Reviewed the delta since round 1 (a07e82bf8..05b39175f; the only product commit is 4a14bf234) against the four round 1 findings, the task and the implementer's restatement.

Parser: traced ParseParameter with the new lookahead. A present closing brace takes the Consume path as before. A balanced parameter with an extra token reports NURU_P006 at that token. An unterminated parameter reports NURU_P002 whether it is followed by the end of input, an option or another parameter. A description that runs to the end of input also still reports NURU_P002. The lookahead is bounded by the token list and runs only on the error path. The new tests assert exact positions and lengths and do not weaken existing ones.

Deletion: Merge had no callers, and removing it leaves no new orphan. The three remaining ServiceExtractionResult members are untouched.

Docs: the changelog entries match the behavior, and both presentation trees match the locators folder. The NURU_P002 and NURU_P006 descriptions elsewhere agree with the code.

Recorded gates: work.md records a clean build, parser-12 with 32 tests, generator-72b with 10 tests, and an audit with no failures. That covers this delta and closes the generator-72b gap noted in round 1. No full suite run is recorded, so CI must cover it.

The restatement still matches the task, so there is no misread to record. Conclusion: clean, with no open findings.
