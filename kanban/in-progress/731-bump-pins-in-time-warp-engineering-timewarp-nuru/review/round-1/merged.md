# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c013f9fa3ced55ba1285bf33788b2152cbe6a41a..86ec9a778c1cdd06bbb3a0cf22df4a5f37a452af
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

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.31 to 4.0.0-beta.33, but the task 570 proof was not recaptured. The comment directly above the pin (lines 34-36) says the committed capture came from beta.31 and to rerun proof/capture.sh after a bump. Trigger (produced): the pin change in commit 690bb5019, which touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof; work.md records no capture run. Impact: calc.cs now resolves beta.33 while the props comment, calc.cs:4, capture.sh:2 and readme.md (lines 3, 5 and 40) all say beta.31, and nothing shows the proof passes on the pinned package. The proof runfile is this pin's only consumer. Fix: keep the beta.33 pin, run kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh, commit any changed capture files, update the version named in the props comment, calc.cs, capture.sh and readme.md, and record the PASS/FAIL counts in work.md. If a check fails or the output changes, explain why. Precedent: task 640 round 1 M1 was the same defect and was fixed this way. Recurrence: a dev-CLI audit check could compare the pin with the version named in the proof files (proposed, not needed for this task).

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity, documentation drift. The migration notes (line 24) and the Unreleased section of changelog.md (line 88) still tell consumers to use TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.20 or later. The packed TimeWarp.Nuru.DevCli 4.0.0-beta.35 nuspec now requires 3.0.0-beta.22 for both. Trigger (produced): an org repo that pins Amuru directly follows the notes, stays on beta.20 and upgrades DevCli. Impact: restore fails with NU1605, the failure this paragraph exists to prevent. Fix: change both Amuru minimums to 3.0.0-beta.22 in the two files and leave the Terminal minimum at 2.0.0-beta.11, which still matches the nuspec. Precedent: task 728 round 1 M1 was the same finding for beta.20. Recurrence: a check that compares the documented minimums with the central pins (proposed).

### M3 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/731-bump-pins-in-time-warp-engineering-timewarp-nuru/work.md:16

Opportunity. ## Results names only the two Amuru pins and the version bump. The commit also moves TimeWarp.Jaribu from 1.0.0-beta.27 to 1.0.0-beta.29 and TimeWarp.Nuru from 4.0.0-beta.31 to 4.0.0-beta.33, adds 17 Process entries to BannedSymbols.txt, and removes the TWA002 setting and four style options from .editorconfig, with the matching suppression-baseline.json entry. Trigger (produced): someone reads the record to see what shipped. Impact: the test framework bump and the wider process ban have no stated source. The changes themselves are not in question; they look like ganda repo audit --fix output, which is policy to commit. Fix: add one or two sentences to ## Results that list these changes and say where they came from. Recurrence: none needed.

## Reviewer summary

Round 1 needs a fix pass: one bug, one suggestion and one nit are open.

**What is correct:** Both Amuru pins move to 3.0.0-beta.22 and `<Version>` moves to 4.0.0-beta.35, as the task asks. The packed DevCli nuspec in `artifacts/packages` declares 4.0.0-beta.35 with both Amuru dependencies at beta.22, which matches the recorded smoke check. The implementer restatement matches the task, so there is no misread to record.

**What is open:**
- **M1 (bug):** The TimeWarp.Nuru proof pin moved from beta.31 to beta.33, but the task 570 proof was not recaptured. The comment directly above the pin requires that.
- **M2 (suggestion):** The changelog and the DevCli migration notes still give beta.20 as the minimum Amuru version. The new package requires beta.22. Task 728 had the same finding.
- **M3 (nit):** `## Results` does not mention the Jaribu pin, the Nuru proof pin, `BannedSymbols.txt` or the `.editorconfig` changes.

**Checks:** I read the diff, the work record, the proof files, the earlier reviews for tasks 640 and 728, and the packed nuspec. I ran no build, test, audit or hook. The branch is 3 commits behind master, and those commits only touch this task's kanban files.

I left `work.md` unchanged because there is no disposition yet.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
