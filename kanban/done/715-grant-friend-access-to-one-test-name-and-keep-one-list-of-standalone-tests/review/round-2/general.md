# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 035fa2ceb0f556c06e7cbff56164a7a98404c4e9..281eb831ad7366357885e9a893656eadac72bbcf
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:45

Violation. The rewritten standalone runner did not compile: TWA0023 rejected the identifiers `props` and `item`, so the standalone CI phase could not start. Fixed in f1d26eb39 by renaming them to `propsXDocument` and `xElement`, with no suppression. Targeted command: `dotnet build tests/ci-standalone/run-standalone-tests.cs`, run to confirm this one bug is gone; it exited 0. The build is now recorded under How to validate in work.md. Recurrence: TWA0023 already catches this when the file is built.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:54

Opportunity. The dual-phase extras missed routing-37-unknown-options.cs, whose `--Section:Key=value` rejection assertion is compiled only when JARIBU_MULTI is not set, so no CI phase ran it. Fixed in f1d26eb39: the file is in the extras, work.md records 19 passing standalone tests for it, and the counts now say six extras and 62 paths. A comparison confirmed 62 distinct existing test files, with routing-37 the only addition to the original list.

### M3 — Severity: nit — Status: fixed

- Location: .agent/local/nuru-specific.md:48

Opportunity, documentation drift. The NURU_A003 bullet sent agents to the old list in the standalone runner. Fixed in f1d26eb39: it now names a `CiTestExcludes` entry in tests/ci-tests/Directory.Build.props, which is the list the runner reads.

## Reviewer notes

Reviewed the fix delta 035fa2ceb..281eb831a: the standalone runner, the NURU_A003 agent instruction and the updated work.md record. The runner compiles (targeted build, exit 0). Its list resolves to 56 CiTestExcludes entries plus 6 extras, all distinct and present. I listed every test file with more than one `#if !JARIBU_MULTI` guard: each is excluded from multi mode or in the extras, except repl-50, which the PTY driver runs, and operation-renderer-output, where round 1 found the second guard covers only a using. The instruction now names the correct list. The recorded validation covers the delta. The restated goal matches the task, and the file-count difference is documented under Spec corrections. No check was silenced or weakened. Conclusion: M1, M2 and M3 are fixed, there are no new findings, and the disposition is clean.
