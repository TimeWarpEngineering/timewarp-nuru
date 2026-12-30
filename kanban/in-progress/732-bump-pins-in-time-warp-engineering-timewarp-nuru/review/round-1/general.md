# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1f97ca60d73ed8cdfe6f6fe262baaa50cf196547..930b752bc19b3eb1e7cfa69703d559c239a8204f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Packages.props:37

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.33 to 4.0.0-beta.35 without recapturing the task 570 proof. The comment directly above the pin (lines 34-36) says the committed capture came from beta.33 and to rerun proof/capture.sh after a bump. Trigger (produced): this diff changes the pin and touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof/. Impact: calc.cs:4, capture.sh:2 and readme.md:3 say the sample uses beta.33 while it now restores beta.35, and the committed capture is not evidence for the pinned package. Fix: run proof/capture.sh on beta.35, commit any changed capture files, and update the version in the Directory.Packages.props comment, calc.cs, capture.sh and readme.md (lines 3, 5 and 40). Record the PASS and FAIL counts and any output change in work.md. Recurrence: this is the same miss as task 731 M1. A proposed ganda repo audit or dev audit check could compare the pin with the version named in the proof files.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The migration notes tell consumers to raise direct TimeWarp.Amuru and TimeWarp.Amuru.Tools pins to at least 3.0.0-beta.22, and changelog.md:88 says DevCli requires 3.0.0-beta.22 or later. The packed TimeWarp.Nuru.DevCli 4.0.0-beta.36 nuspec requires 3.0.0-beta.23 for both. Trigger (produced): an org repo that follows the notes and pins Amuru at beta.22 while upgrading DevCli to beta.36. Impact: restore fails with NU1605, the error this paragraph exists to prevent. Fix: change beta.22 to beta.23 in both places. Recurrence: this is the same miss as task 731 M2. Point the text at the package's declared dependency instead of a number, or add a check that compares the documented minimum with Directory.Packages.props.

### M3 — Severity: nit — Status: open

- Location: kanban/in-progress/732-bump-pins-in-time-warp-engineering-timewarp-nuru/work.md:16

Opportunity. Results lists only the Amuru, Amuru.Tools and Nuru version changes. The diff also moves TimeWarp.Jaribu from 1.0.0-beta.29 to 1.0.0-beta.31 and the TimeWarp.Nuru proof pin from 4.0.0-beta.33 to 4.0.0-beta.35. Neither is in the task or the restatement. Trigger (produced): reading Results to learn what this pull request changed. Impact: the test framework bump that every test runs on is not recorded. Fix: name both pin moves in Results and say what made them (task 731 recorded the same kind of moves as coming from ganda repo audit --fix; confirm that here). Recurrence: this is the same miss as task 731 M3; judgment only, no check proposed.

## Reviewer notes

Reviewed the full diff of master...930b752bc (Directory.Packages.props, source/Directory.Build.props and the task kitchen) against the task, the implementer restatement and the recorded Results. The requested pins and version are correct, and the packed DevCli 4.0.0-beta.36 nuspec declares both Amuru dependencies at 3.0.0-beta.23. The restatement matches the task.

Upstream changes: the Amuru beta.22 to beta.23 source diff touches only its Directory.Packages.props and version. The Jaribu beta.29 to beta.31 diff swaps an internal attribute for a generated one and adds near-miss warnings for void methods named X_Should_Y. A search of tests/ for public static void methods with that name shape returned no matches.

Three gaps remain, each a repeat of a task 731 finding: the task 570 proof was not recaptured after its pin moved (M1), the documented Amuru minimums are one release behind the package (M2), and Results omits the Jaribu and Nuru proof pin moves (M3).

The recorded gates cover the build, the package manifest, one 8-case test file and the audit. No full test run on Jaribu beta.31 is recorded, so CI must supply it. No gate was run in this review.
