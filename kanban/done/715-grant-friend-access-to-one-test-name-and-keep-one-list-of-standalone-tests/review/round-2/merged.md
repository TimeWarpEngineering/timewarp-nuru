# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 035fa2ceb0f556c06e7cbff56164a7a98404c4e9..281eb831ad7366357885e9a893656eadac72bbcf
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
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:45

Violation. The rewritten standalone runner did not compile: TWA0023 rejected the identifiers `props` and `item`, so the standalone CI phase could not start. Fixed in f1d26eb39 by renaming them to `propsXDocument` and `xElement`, with no suppression. Targeted command: `dotnet build tests/ci-standalone/run-standalone-tests.cs`, run to confirm this one bug is gone; it exited 0. The build is now recorded under How to validate in work.md. Recurrence: TWA0023 already catches this when the file is built.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:54

Opportunity. The dual-phase extras missed routing-37-unknown-options.cs, whose `--Section:Key=value` rejection assertion is compiled only when JARIBU_MULTI is not set, so no CI phase ran it. Fixed in f1d26eb39: the file is in the extras, work.md records 19 passing standalone tests for it, and the counts now say six extras and 62 paths. A comparison confirmed 62 distinct existing test files, with routing-37 the only addition to the original list.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: .agent/local/nuru-specific.md:48

Opportunity, documentation drift. The NURU_A003 bullet sent agents to the old list in the standalone runner. Fixed in f1d26eb39: it now names a `CiTestExcludes` entry in tests/ci-tests/Directory.Build.props, which is the list the runner reads.

## Reviewer summary

Round 2 review of task 715 at 281eb831a, covering the fix delta since 035fa2ceb (two product files: the standalone runner and one agent instruction). All three round 1 findings are fixed and there are no new ones.

M1: the standalone runner now compiles. I ran one targeted command, `dotnet build tests/ci-standalone/run-standalone-tests.cs`, to confirm that the TWA0023 errors were gone; it exited 0. I ran it twice, the second time to capture the exit code. M2: routing-37 is in the runner's extras. A Python comparison found 56 exclusions plus 6 extras, 62 distinct existing test files, with routing-37 the only addition to the original list. M3: the NURU_A003 instruction now points to CiTestExcludes.

The goal restatement matches the task. The difference between the card's "three files" and the actual six is recorded under Spec corrections in work.md, so there is no misread to log. I added the review disposition (clean, 2 rounds) to Results in work.md and left it unstaged for the host.

I did not run the full build, the test suite, the audit or the hooks. Remaining risk: neither the full standalone phase nor most test files have a recorded run under the shared assembly name; only five test files were recorded, so CI has to confirm the rest. The branch was also 23 commits behind its base according to `ganda context`, which did not fetch.
