# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 36ee89cbf4da63c794c779cfaaaf98d5ae56e30b..c787927e0b92a002d9287b707b4c62196b52bd8e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:288

Violation, now fixed. The coverage check did not report routes shadowed by a typed higher route, although a failed scalar conversion ends dispatch with exit 1. Commit 53ebd8b24 drops the type comparison for positional parameters and non-repeated options and keeps it for repeated options, whose element type affects how many tokens they take. Pairs that NURU_R001 already reports are skipped, so they get no second diagnostic. The matcher emitters confirm that built-in, Uri, FileInfo, DirectoryInfo, custom and enum scalar conversions all return 1 on failure. The new test Should_report_shadows_when_scalar_conversion_fails_after_matching covers one positional and one option pair, and the Design region states the rule.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:277

Opportunity, now fixed. A raw catch-all that ranks above another route was never reported as shadowing it. Covers now returns true when only one route is raw and the higher route's first positional is the raw catch-all, so `{**args}` beside `Map("")` reports NURU_R003. A raw route cannot have options or other parameters (NURU_S011), so checking the first positional is enough. Literal-prefixed raw routes stay silent because a leading configuration override can make them miss. The Design region records that choice.

### M3 — Severity: nit — Status: wontfix

- Location: tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs:171

Opportunity. No test reaches the rule that a literal-prefixed raw route stays silent. The test pairs `tail {file}` with `tail {**args}`, but their required signatures differ (`tail {P}` and `tail`), so the pair is never compared. Trigger: change overlap-validator.cs:278 to return true for any higher raw route; by reading, all tests would still pass. Impact: a later edit could start reporting `tail` beside `tail {**args}` unnoticed. Fix: add `tail` beside `tail {**args}` to the test and expect no NURU_R003 for it. Recurrence: that test. Wontfix: the code and its Design region are correct, the pair in the test is the one round 1 asked for, and the gap does not justify another fix pass.

## Reviewer notes

Reviewed the delta since round 1: the changes to overlap-validator.cs, the two new generator-30 tests and the updated work.md record. Checked M1 against the emitted positional and option conversions and the repeated-option parsing, and M2 against the raw route matching, the raw-alone rule (NURU_S011) and the routing-43 override test. Both fixes match how the matcher behaves. The new skip for pairs NURU_R001 reports uses the same signature and constraint test as NURU_R001 itself, so it hides no pair that goes unreported. The recorded results cover the changed files, and the count of 10 tests matches the test file. The goal restatement matches the card. One coverage nit (M3) is recorded as wontfix. No commands beyond read-only inspection were run.
