# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 18ff5bdc319c437dce1ec622fe4e5f519ac50795..8e95f2b57c1cbbe921913a764c2b9ee384f3afa1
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
- Location: Directory.Packages.props:37

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.35 to 4.0.0-beta.36 without recapturing the task 570 proof. Fixed in b412a39bc: work.md records a capture.sh run on published beta.36 with 8 PASS and 0 FAIL and unchanged capture files. The capture files on disk were rewritten during the fix pass and have no git diff, which agrees with that record. The Directory.Packages.props comment, calc.cs, capture.sh and readme.md all name beta.36.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The documented minimum versions for Amuru, Amuru.Tools and Contracts were lower than the versions the packages declare. Fixed in b412a39bc: changelog.md and migration-notes.md give 3.0.0-beta.24 for both Amuru packages, and the Mediator 15 guide gives TimeWarp.Contracts 2.0.0-beta.43 for Nuru 4.0.0-beta.37. The notes and the guide also tell readers to use at least the version their package declares. These numbers match the nuspecs in the built beta.37 packages.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/733-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-nuru/work.md:21

Opportunity. Results did not mention five pin moves in the diff. Fixed in b412a39bc: Results names the Amuru, Amuru.Tools, Contracts, Jaribu and Nuru proof pin moves with old and new versions and attributes them to the package-pin-currency audit check. How to validate now lists the expected Amuru and Contracts versions.

## Reviewer summary

Round 2 review of task 733 at 8e95f2b57 is clean. The fix pass resolved all three round 1 findings, and I found no new problems in the changes since then.

- M1 (bug), fixed: the task 570 proof was recaptured on Nuru 4.0.0-beta.36, with 8 PASS and 0 FAIL recorded. The version in the pin comment, calc.cs, capture.sh and readme.md now matches the pin.
- M2 (suggestion), fixed: the changelog, DevCli migration notes and Mediator 15 guide now give minimum versions that match the built beta.37 packages.
- M3 (nit), fixed: Results names the five extra pin moves and says the audit's package-pin-currency check made them.

The implementer's restatement still matches the task, so there is no misread to record. I checked by reading the diff, the recorded Results, the proof files and the dependency lists inside the built beta.37 packages. I ran no build, test, audit or capture. The recorded build passed with no warnings or errors, and the recorded audit had zero failures and five warnings.

I added the review disposition to Results in work.md and left it unstaged for the host. One follow-up: tasks 732 and 733 both hit these same three misses, so a check that compares the proof pin with the version named in the proof files would help on the next wave.
