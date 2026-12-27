# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3dad64a525f0a38cc65ad5c0d48e8f30d03da027..035fa2ceb0f556c06e7cbff56164a7a98404c4e9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:45

Violation. The rewritten standalone runner does not compile. Trigger (produced): any run of the file, including the standalone CI job and the second phase of run-ci-tests.cs. Targeted command: `dotnet build tests/ci-standalone/run-standalone-tests.cs -v q`, run because the recorded validation never compiled this file and the new identifiers looked likely to break the type-stem rule. Output: (45,11) error TWA0023: Identifier 'props' must end with type stem 'XDocument'; (49,13) error TWA0023: Identifier 'item' must end with type stem 'XElement'. Impact: none of the 61 standalone files nor the PTY driver runs, and CI goes red. Fix: rename `props` to a name such as `propsXDocument` and the lambda parameter `item` to `xElement`. Do not suppress TWA0023. Then compile the runner and record that command and result under `### How to validate` in work.md, replacing the 'CI runs it' line, which left the changed driver uncovered. Recurrence: TWA0023 already catches this; the gap was that the file was never built.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:50

Opportunity. The list of dual-phase extras misses a sixth file. tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs:49-54 gates the `--Section:Key=value` rejection assertion behind `#if !JARIBU_MULTI`, and its Design region says only standalone runs test it. The file is not in CiTestExcludes and not in the runner's extras. Trigger (produced): every CI run; multi mode compiles the assertion out and the standalone phase never runs the file. Impact: that assertion never runs in CI, which is the gap RR-surface-11 describes. It predates this change (the old runner missed it too), but work.md states that five files have cases beyond the entry point, and that count is wrong. Fix: add routing-37-unknown-options.cs to the extras, run that file once standalone, and correct the counts in work.md (six extras, 62 paths). The other files with a second guard need nothing: repl-50 is run by the PTY driver, and operation-renderer-output gates only a using. Recurrence: a check that any multi-included test file with a `#if !JARIBU_MULTI` block beyond its entry point is in the extras (proposed; not required here).

### M3 — Severity: nit — Status: open

- Axis: general
- Location: .agent/local/nuru-specific.md:48

Opportunity, documentation drift caused by this change. The NURU_A003 bullet tells agents that a standalone-only test needs `#if !JARIBU_MULTI` plus an entry in the standalone list in tests/ci-standalone/run-standalone-tests.cs. The runner now takes standalone-only files from CiTestExcludes in tests/ci-tests/Directory.Build.props, and its own list holds only files that also run in multi mode. Trigger (produced): an agent following the instruction adds the file to the runner's extras. Impact: the file is still compiled into the multi-mode assembly as an empty include, or is run twice if it is also excluded. Fix: point the bullet at CiTestExcludes in tests/ci-tests/Directory.Build.props. Recurrence: none needed, since there is now one list to name.

## Reviewer summary

Round 1 review of task 715 at 035fa2ceb. The design matches the task, but the rewritten standalone runner does not compile, so the change needs a fix pass.

What holds: test runfiles share the assembly name TimeWarp.Nuru.Tests. Nuru, Parsing and Search each grant only that name. The generated lists and their script are gone, and devcli-consumer-check stays ungranted because it imports the root props directly. The runner's new list (56 CiTestExcludes entries plus 5 extras) matches the previous 61 paths exactly, with no duplicates or missing files.

What does not hold: (M1, bug) tests/ci-standalone/run-standalone-tests.cs fails with two TWA0023 errors, so the standalone CI phase cannot start. The recorded validation never compiled that file; it says "CI runs it". (M2, suggestion) routing-37 also has a standalone-only assertion that neither CI phase runs. This gap predates the change. (M3, nit) an agent instruction still points at the old standalone list.

Commands run: read-only inspection, a Python comparison of the old and new lists, and one targeted command, `dotnet build tests/ci-standalone/run-standalone-tests.cs -v q`. I ran that because the runner was never compiled and its new variable names looked likely to break the type-stem naming analyzer. I did not run the full build, the test suite, the audit or the hooks. Most test files have not been run under the shared assembly name; only four were recorded, so CI has to confirm the rest.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
