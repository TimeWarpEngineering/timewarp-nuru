# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1f97ca60d73ed8cdfe6f6fe262baaa50cf196547..930b752bc19b3eb1e7cfa69703d559c239a8204f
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
- Location: Directory.Packages.props:37

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.33 to 4.0.0-beta.35 without recapturing the task 570 proof. The comment directly above the pin (lines 34-36) says the committed capture came from beta.33 and to rerun proof/capture.sh after a bump. Trigger (produced): this diff changes the pin and touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof/. Impact: calc.cs:4, capture.sh:2 and readme.md:3 say the sample uses beta.33 while it now restores beta.35, and the committed capture is not evidence for the pinned package. Fix: run proof/capture.sh on beta.35, commit any changed capture files, and update the version in the Directory.Packages.props comment, calc.cs, capture.sh and readme.md (lines 3, 5 and 40). Record the PASS and FAIL counts and any output change in work.md. Recurrence: this is the same miss as task 731 M1. A proposed ganda repo audit or dev audit check could compare the pin with the version named in the proof files.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The migration notes tell consumers to raise direct TimeWarp.Amuru and TimeWarp.Amuru.Tools pins to at least 3.0.0-beta.22, and changelog.md:88 says DevCli requires 3.0.0-beta.22 or later. The packed TimeWarp.Nuru.DevCli 4.0.0-beta.36 nuspec requires 3.0.0-beta.23 for both. Trigger (produced): an org repo that follows the notes and pins Amuru at beta.22 while upgrading DevCli to beta.36. Impact: restore fails with NU1605, the error this paragraph exists to prevent. Fix: change beta.22 to beta.23 in both places. Recurrence: this is the same miss as task 731 M2. Point the text at the package's declared dependency instead of a number, or add a check that compares the documented minimum with Directory.Packages.props.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/732-bump-pins-in-time-warp-engineering-timewarp-nuru/work.md:16

Opportunity. Results lists only the Amuru, Amuru.Tools and Nuru version changes. The diff also moves TimeWarp.Jaribu from 1.0.0-beta.29 to 1.0.0-beta.31 and the TimeWarp.Nuru proof pin from 4.0.0-beta.33 to 4.0.0-beta.35. Neither is in the task or the restatement. Trigger (produced): reading Results to learn what this pull request changed. Impact: the test framework bump that every test runs on is not recorded. Fix: name both pin moves in Results and say what made them (task 731 recorded the same kind of moves as coming from ganda repo audit --fix; confirm that here). Recurrence: this is the same miss as task 731 M3; judgment only, no check proposed.

## Reviewer summary

Round 1 needs a fix pass: one bug, one suggestion and one nit are open. All three repeat findings from task 731, the previous pin wave.

What is correct: both Amuru pins move to 3.0.0-beta.23 and <Version> moves to 4.0.0-beta.36, as the task asks. The packed DevCli nuspec in artifacts/packages declares 4.0.0-beta.36 with both Amuru dependencies at beta.23, which matches the recorded smoke check. The implementer restatement matches the task, so there is no misread to record.

What is open:
- M1 (bug): the TimeWarp.Nuru proof pin moved from beta.33 to beta.35, but the task 570 proof was not recaptured. The comment directly above the pin requires that.
- M2 (suggestion): the changelog and the DevCli migration notes still give beta.22 as the minimum Amuru version. The new package requires beta.23.
- M3 (nit): Results does not mention the Jaribu and Nuru proof pin moves.

Upstream risk looks low. The Amuru beta.22 to beta.23 source diff only changes its package pins and version. Jaribu beta.29 to beta.31 adds a warning for void methods named like tests, and a search of tests/ for public static void methods with _Should_ in the name found none.

I ran no build, test, audit or hook; I read the diff, the recorded results, the packed nuspec and the upstream source diffs. The record shows a passing build, one 8-case test file and an audit with 0 failures. It shows no full test run on Jaribu beta.31, so CI has to supply that.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
