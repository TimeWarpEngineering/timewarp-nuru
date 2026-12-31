# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 18ff5bdc319c437dce1ec622fe4e5f519ac50795..8e95f2b57c1cbbe921913a764c2b9ee384f3afa1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: Directory.Packages.props:37

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.35 to 4.0.0-beta.36 without recapturing the task 570 proof. Fixed in b412a39bc: work.md records a capture.sh run on published beta.36 with 8 PASS and 0 FAIL and unchanged capture files. The capture files on disk were rewritten during the fix pass and have no git diff, which agrees with that record. The Directory.Packages.props comment, calc.cs, capture.sh and readme.md all name beta.36.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The documented minimum versions for Amuru, Amuru.Tools and Contracts were lower than the versions the packages declare. Fixed in b412a39bc: changelog.md and migration-notes.md give 3.0.0-beta.24 for both Amuru packages, and the Mediator 15 guide gives TimeWarp.Contracts 2.0.0-beta.43 for Nuru 4.0.0-beta.37. The notes and the guide also tell readers to use at least the version their package declares. These numbers match the nuspecs in the built beta.37 packages.

### M3 — Severity: nit — Status: fixed

- Location: kanban/in-progress/733-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-nuru/work.md:21

Opportunity. Results did not mention five pin moves in the diff. Fixed in b412a39bc: Results names the Amuru, Amuru.Tools, Contracts, Jaribu and Nuru proof pin moves with old and new versions and attributes them to the package-pin-currency audit check. How to validate now lists the expected Amuru and Contracts versions.

## Reviewer notes

I reviewed the changes since round 1 (18ff5bdc3 to 8e95f2b57): the proof pin comment, the task 570 proof files, the changelog, the DevCli migration notes, the Mediator 15 guide and the kitchen record. I also rechecked the full product diff against the task and the implementer restatement.

M1, M2 and M3 are fixed. I compared the documented versions with the nuspecs inside the built beta.37 packages. Nuru declares Amuru 3.0.0-beta.24, Contracts 2.0.0-beta.43, and Mediator and Mediator.Generators 15.0.0-beta.14. DevCli declares Amuru and Amuru.Tools 3.0.0-beta.24, Mediator 15.0.0-beta.14 and Terminal 2.0.0-beta.11. The text agrees with all of them.

A search for the old version numbers found no stale current-version claims in the user docs. The remaining matches I saw are history entries and closed task records.

The fix pass changed only comments, documentation and the kitchen record. The recorded build, capture and audit results cover the change. I ran no gates and no targeted command to test a suspected bug. I found no new issues.
