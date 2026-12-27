# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 142e99c1af644ebfc68569e729ce52165cbacd1d..203fef29705f61abdabca5640fb16a528b5c620d
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: Directory.Packages.props:38

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.28 to 4.0.0-beta.31, but the task 570 proof was not recaptured. The comment directly above the pin (lines 35-37) says the committed capture came from beta.28 and that a bump means rerunning proof/capture.sh. Trigger (produced): the audit --fix package refresh in commit 77d7fef79. That commit touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof, and work.md records no capture run. Task 640 M1 was the same defect and was fixed by a recapture. Impact: calc.cs now builds against beta.31 while calc.cs:4, capture.sh:2 and readme.md:3 say beta.28, and nothing shows the proof still passes on the pinned package. Fix: keep the beta.31 pin. Run kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh and expect 8 PASS and 0 FAIL. Commit any changes under proof/capture/. Update the version notes to beta.31 in the Directory.Packages.props comment (name task 650), the calc.cs header, the capture.sh header and readme.md (version, newest-on-nuget.org date, history line, recapture line). Record the run in work.md under Results. Recurrence: a dev-CLI audit check could compare the pin with the version named in the proof files (proposed, not needed for this fix).

## Reviewer summary

Round 1 found one open bug, so this needs a fix pass. The removal of TimeWarp.Builder itself is correct.

**What works:** all six builders lost only the interface. Every Build() and Done() method keeps its body and return type, and no replacement interface was added. The package reference, its version and the global using are gone. A search of the tracked files outside kanban found no other use of the package or its two interfaces. The implementer's restatement matches the task, so there is no misread to record.

**M1 (open):** the audit's package refresh moved the TimeWarp.Nuru pin from 4.0.0-beta.28 to 4.0.0-beta.31. The comment above that pin says a bump means rerunning the task 570 proof capture. No rerun is recorded, and the proof files still say beta.28. Task 640 had the same finding and fixed it by rerunning the capture.

**Gates:** I ran no build, tests or audit. I read the diff and the recorded results: a clean build, three test files passing, two sample smokes, 68 samples compiled, and an audit with no failures. The full test suite is not recorded as run, so the Jaribu beta.25 to beta.27 bump relies on CI for the other tests.

**Follow-up outside this task:** TimeWarp.Builder still restores transitively through TimeWarp.Terminal and TimeWarp.Ramani, as work.md notes. It leaves Nuru's dependency graph only when those packages drop it.

I added a short round 1 note under Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
