# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c060096eadd9c6e1a2c88142f267310ba225041b..18ff5bdc319c437dce1ec622fe4e5f519ac50795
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

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.35 to 4.0.0-beta.36 without recapturing the task 570 proof. The comment directly above the pin (lines 34-36) says the committed capture came from beta.35 and to rerun proof/capture.sh after a bump. Trigger (produced): this diff changes the pin and touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof/. Impact: calc.cs:4, capture.sh:2 and readme.md:3 say the sample uses beta.35 while the pin now selects beta.36, and the committed capture is not evidence for the pinned package. Fix: run proof/capture.sh on beta.36, commit any changed capture files, and update the version in the Directory.Packages.props comment, calc.cs, capture.sh and readme.md (lines 3, 5 and 40). Record the PASS and FAIL counts and any output change in work.md. Recurrence: this is the same miss as task 732 M1. A proposed ganda repo audit or dev audit check could compare the pin with the version named in the proof files.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The migration notes tell consumers to raise direct TimeWarp.Amuru and TimeWarp.Amuru.Tools pins to at least 3.0.0-beta.23, and changelog.md:88 says DevCli requires 3.0.0-beta.23 or later. The built TimeWarp.Nuru.DevCli 4.0.0-beta.37 nuspec requires 3.0.0-beta.24 for both. Trigger (produced): an org repo that follows the notes and pins Amuru at beta.23 while upgrading DevCli to beta.37. Impact: restore fails with NU1605, the error this paragraph exists to prevent. Fix: change beta.23 to beta.24 in both places. The same drift, older than this change, is in documentation/user/guides/migrating-to-timewarp-mediator-15.md lines 3, 90 and 109: they give TimeWarp.Contracts 2.0.0-beta.31 as the minimum, while the built TimeWarp.Nuru 4.0.0-beta.37 nuspec requires 2.0.0-beta.43. Correct those in the same pass. Recurrence: this is the same miss as task 732 M2. Point the text at the version the package declares, as the notes already do for TimeWarp.Mediator, instead of a number that goes stale on every wave.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/733-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-nuru/work.md:19

Opportunity. Results lists only the two Mediator pins and the Nuru version. The diff also moves TimeWarp.Amuru and TimeWarp.Amuru.Tools from 3.0.0-beta.23 to beta.24, TimeWarp.Jaribu from 1.0.0-beta.31 to beta.32, TimeWarp.Contracts from 2.0.0-beta.41 to beta.43, and the TimeWarp.Nuru proof pin from 4.0.0-beta.35 to beta.36. None of these is in the task or the restatement. Trigger (produced): reading Results to learn what this pull request changed. Impact: Amuru and Contracts are declared dependencies of the published packages, so consumer minimums rise without a record, and the test framework bump is not recorded either. Fix: name the five pin moves in Results and say what made them. Task 732 recorded the same kind of moves as coming from the package-pin-currency check of ganda repo audit --fix; confirm that here. Also add the Amuru and Contracts versions to the expected manifest contents under How to validate. Do not revert the bumps. Recurrence: this is the same miss as task 732 M3; judgment only, no check proposed.

## Reviewer summary

I reviewed task 733 at 18ff5bdc3. The requested change is correct. TimeWarp.Mediator and TimeWarp.Mediator.Generators are at 15.0.0-beta.14, and the Nuru version is 4.0.0-beta.37. The implementer's restatement matches the task, so there is no misread to record.

The diff also moves five pins the task did not ask for: Amuru, Amuru.Tools, Jaribu, Contracts and the TimeWarp.Nuru proof pin. Those bumps are compatible and I am not asking to revert them, but their follow-up work is missing. Task 732's round 1 raised the same three problems.

- M1 (bug): the TimeWarp.Nuru proof pin moved from beta.35 to beta.36, but the task 570 proof was not recaptured. The comment directly above the pin requires that.
- M2 (suggestion): the changelog and the DevCli migration notes give beta.23 as the minimum Amuru version, but the new package requires beta.24. The Mediator 15 guide has the same problem with its TimeWarp.Contracts minimum.
- M3 (nit): Results does not mention the five extra pin moves.

I checked by reading only: the diff, the recorded Results, the nuspecs in the NuGet cache and the already built beta.37 packages. I ran no build, test, audit or capture. The review is blocked for a fix pass on M1, M2 and M3.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
