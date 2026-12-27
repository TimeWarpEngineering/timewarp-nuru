# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 36ee89cbf4da63c794c779cfaaaf98d5ae56e30b..c787927e0b92a002d9287b707b4c62196b52bd8e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:288

Violation, now fixed. The coverage check did not report routes shadowed by a typed higher route, although a failed scalar conversion ends dispatch with exit 1. Commit 53ebd8b24 drops the type comparison for positional parameters and non-repeated options and keeps it for repeated options, whose element type affects how many tokens they take. Pairs that NURU_R001 already reports are skipped, so they get no second diagnostic. The matcher emitters confirm that built-in, Uri, FileInfo, DirectoryInfo, custom and enum scalar conversions all return 1 on failure. The new test Should_report_shadows_when_scalar_conversion_fails_after_matching covers one positional and one option pair, and the Design region states the rule.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:277

Opportunity, now fixed. A raw catch-all that ranks above another route was never reported as shadowing it. Covers now returns true when only one route is raw and the higher route's first positional is the raw catch-all, so `{**args}` beside `Map("")` reports NURU_R003. A raw route cannot have options or other parameters (NURU_S011), so checking the first positional is enough. Literal-prefixed raw routes stay silent because a leading configuration override can make them miss. The Design region records that choice.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs:171

Opportunity. No test reaches the rule that a literal-prefixed raw route stays silent. The test pairs `tail {file}` with `tail {**args}`, but their required signatures differ (`tail {P}` and `tail`), so the pair is never compared. Trigger: change overlap-validator.cs:278 to return true for any higher raw route; by reading, all tests would still pass. Impact: a later edit could start reporting `tail` beside `tail {**args}` unnoticed. Fix: add `tail` beside `tail {**args}` to the test and expect no NURU_R003 for it. Recurrence: that test. Wontfix: the code and its Design region are correct, the pair in the test is the one round 1 asked for, and the gap does not justify another fix pass.

## Reviewer summary

Round 2 reviewed the fix commit 53ebd8b24 on task 684 (branch tip c787927e0). Both round 1 findings are fixed and nothing is open.

- M1 (bug): a typed parameter or single-value option now counts as covering the later route, so `get {id:int} --verbose` beside `get {name}` reports NURU_R003 again. I read the generated matching code: a failed conversion of one of these values returns exit 1 and never tries the next route.
- M2 (suggestion): a bare `{**args}` beside the empty route now reports NURU_R003. A raw route that starts with a literal stays silent on purpose, because a configuration override placed first can make it miss.

I recorded one new nit, M3, as wontfix. The rule that literal-prefixed raw routes stay silent has no test that reaches it. The code is right, so it does not hold the walk. The disposition is accepted-exceptions.

The goal restatement matches the card, so there is no misread to record. I did not run the build, tests or audit. The recorded results cover the build, the two focused test files (10 of 10 and 19 of 19) and the audit. They do not include a full CI test run, so CI still has to confirm that the new alias checks raise no errors elsewhere.

Possible follow-up, outside this card: the Design note at the top of route-matcher-emitter.type-conversions.cs still says a failed conversion skips the route, but the code returns an error. That was there before this change.

I updated the review notes in work.md and wrote review/disposition.md. Both are unstaged for the host.
