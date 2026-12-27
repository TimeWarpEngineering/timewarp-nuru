# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3dad64a525f0a38cc65ad5c0d48e8f30d03da027..035fa2ceb0f556c06e7cbff56164a7a98404c4e9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:45

Violation. The rewritten standalone runner does not compile. Trigger (produced): any run of the file, including the standalone CI job and the second phase of run-ci-tests.cs. Targeted command: `dotnet build tests/ci-standalone/run-standalone-tests.cs -v q`, run because the recorded validation never compiled this file and the new identifiers looked likely to break the type-stem rule. Output: (45,11) error TWA0023: Identifier 'props' must end with type stem 'XDocument'; (49,13) error TWA0023: Identifier 'item' must end with type stem 'XElement'. Impact: none of the 61 standalone files nor the PTY driver runs, and CI goes red. Fix: rename `props` to a name such as `propsXDocument` and the lambda parameter `item` to `xElement`. Do not suppress TWA0023. Then compile the runner and record that command and result under `### How to validate` in work.md, replacing the 'CI runs it' line, which left the changed driver uncovered. Recurrence: TWA0023 already catches this; the gap was that the file was never built.

### M2 — Severity: suggestion — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:50

Opportunity. The list of dual-phase extras misses a sixth file. tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs:49-54 gates the `--Section:Key=value` rejection assertion behind `#if !JARIBU_MULTI`, and its Design region says only standalone runs test it. The file is not in CiTestExcludes and not in the runner's extras. Trigger (produced): every CI run; multi mode compiles the assertion out and the standalone phase never runs the file. Impact: that assertion never runs in CI, which is the gap RR-surface-11 describes. It predates this change (the old runner missed it too), but work.md states that five files have cases beyond the entry point, and that count is wrong. Fix: add routing-37-unknown-options.cs to the extras, run that file once standalone, and correct the counts in work.md (six extras, 62 paths). The other files with a second guard need nothing: repl-50 is run by the PTY driver, and operation-renderer-output gates only a using. Recurrence: a check that any multi-included test file with a `#if !JARIBU_MULTI` block beyond its entry point is in the extras (proposed; not required here).

### M3 — Severity: nit — Status: open

- Location: .agent/local/nuru-specific.md:48

Opportunity, documentation drift caused by this change. The NURU_A003 bullet tells agents that a standalone-only test needs `#if !JARIBU_MULTI` plus an entry in the standalone list in tests/ci-standalone/run-standalone-tests.cs. The runner now takes standalone-only files from CiTestExcludes in tests/ci-tests/Directory.Build.props, and its own list holds only files that also run in multi mode. Trigger (produced): an agent following the instruction adds the file to the runner's extras. Impact: the file is still compiled into the multi-mode assembly as an empty include, or is run twice if it is also excluded. Fix: point the bullet at CiTestExcludes in tests/ci-tests/Directory.Build.props. Recurrence: none needed, since there is now one list to name.

## Reviewer notes

Reviewed the full diff against the task and the Goal restatement, plus the code it reaches: the root and tests props and targets, the ci-tests props, the runner body, the PTY driver, the consumer-check project, benchmarks, test apps, and every runtime use of the entry assembly or process name.

Restatement: it matches the task, so no misread was recorded. The spec corrections in work.md (MCP list already gone, Search also needs the grant, more than three dual-phase files) are reasonable, though the dual-phase count should be six, not five (M2).

RR-package-10: correct. The shared AssemblyName sits in tests/Directory.Build.props, which every test runfile directory imports. devcli-consumer-check and test-apps do not import it. A search for the internal type names in the benchmarks, samples, tools and test-app projects that lost their grant found no real use. Generated-file output is keyed on the project name, and history is disabled by default in tests, so I found no collision from the shared name. I found no test that asserts a file-derived app name. generator-65 and generator-75 still compile under ungranted names and still check that.

RR-surface-11: the approach is right and the old and new path sets are identical (61 distinct existing files), but the runner fails to compile under TWA0023 (M1). One assertion remains outside both CI phases (M2), and one agent instruction still describes the old list (M3).

Recorded results: they cover the build, four test files and the audit, but not a compile of the changed runner, which is how M1 got through. Conclusion: a fix pass is needed.
