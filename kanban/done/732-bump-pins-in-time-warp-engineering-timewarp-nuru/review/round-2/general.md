# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 930b752bc19b3eb1e7cfa69703d559c239a8204f..5f848f7bfe7fb97bcb686d9efa2c87b4d7296e20
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: Directory.Packages.props:37

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.33 to 4.0.0-beta.35 without recapturing the task 570 proof, which the comment above the pin requires. Fixed in aeb072e70: work.md records a capture.sh run on beta.35 with 8 PASS, 0 FAIL and byte-identical output. The capture files have fix-pass timestamps and no git diff. The Directory.Packages.props comment, calc.cs:4, capture.sh:2 and readme.md lines 3, 5 and 40 now name beta.35. Recurrence: a proposed audit check could compare the pin with the version named in the proof files.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The migration notes and changelog.md:88 gave 3.0.0-beta.22 as the minimum TimeWarp.Amuru and TimeWarp.Amuru.Tools version, while the DevCli beta.36 package requires beta.23. Fixed in aeb072e70: both places now say 3.0.0-beta.23, which matches the packed nuspec. Recurrence: point the text at the package's declared dependency, or add a check that compares the documented minimum with Directory.Packages.props.

### M3 — Severity: nit — Status: fixed

- Location: kanban/in-progress/732-bump-pins-in-time-warp-engineering-timewarp-nuru/work.md:24

Opportunity. Results did not mention the TimeWarp.Jaribu and TimeWarp.Nuru proof pin moves. Fixed in aeb072e70: Results now records Jaribu 1.0.0-beta.29 to 1.0.0-beta.31 and the Nuru proof pin 4.0.0-beta.33 to 4.0.0-beta.35, and names ganda repo audit --fix (package-pin-currency) as the source.

## Reviewer notes

Reviewed the fix delta 930b752bc..5f848f7bf against M1, M2 and M3, the task and the implementer restatement. The delta changes only comments, documentation and kitchen records; no pin, version or product code moved. All three findings are fixed. A search outside kanban/ and artifacts/ found no remaining text that gives beta.22 as the current Amuru minimum or beta.33 as the proof version. The packed DevCli nuspec shows version 4.0.0-beta.36 with both Amuru dependencies at 3.0.0-beta.23. The edited changelog line is under Unreleased. The restatement matches the task. A trial merge with origin/master had no conflicts. No new findings. The recorded results contain no full test run on Jaribu beta.31, so CI has to cover it.
