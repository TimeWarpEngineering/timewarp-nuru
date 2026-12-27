# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 142e99c1af644ebfc68569e729ce52165cbacd1d..203fef29705f61abdabca5640fb16a528b5c620d
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Packages.props:38

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.28 to 4.0.0-beta.31, but the task 570 proof was not recaptured. The comment directly above the pin (lines 35-37) says the committed capture came from beta.28 and that a bump means rerunning proof/capture.sh. Trigger (produced): the audit --fix package refresh in commit 77d7fef79. That commit touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof, and work.md records no capture run. Task 640 M1 was the same defect and was fixed by a recapture. Impact: calc.cs now builds against beta.31 while calc.cs:4, capture.sh:2 and readme.md:3 say beta.28, and nothing shows the proof still passes on the pinned package. Fix: keep the beta.31 pin. Run kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh and expect 8 PASS and 0 FAIL. Commit any changes under proof/capture/. Update the version notes to beta.31 in the Directory.Packages.props comment (name task 650), the calc.cs header, the capture.sh header and readme.md (version, newest-on-nuget.org date, history line, recapture line). Record the run in work.md under Results. Recurrence: a dev-CLI audit check could compare the pin with the version named in the proof files (proposed, not needed for this fix).

## Reviewer notes

Reviewed the full branch diff against master, the six builder files and their Build() and Done() signatures, the package manifests, the changed test, the archived release notes, the task 570 proof files, and the recorded results in work.md.

The interface removal is correct and complete. Only the base lists changed. No tracked file outside kanban still names TimeWarp.Builder, IBuilder<T> or INestedBuilder<T>; the one remaining IBuilder hit is an unrelated non-generic name in a presentation. The two archived release notes were reworded because the task asks to remove every sentence that names the package.

The REPL test edits rename the lambda parameter and use expression bodies. Assertions are unchanged, so no check was weakened. The BannedSymbols.txt text and the Jaribu, Build.Tasks and Nuru version bumps are the audit baseline and are not findings in themselves. The Nuru bump carries a recapture duty that was not met, which is M1.

The recorded gates cover the interface removal: a clean build, targeted builder, group and key-binding tests, and all 68 samples compiled. The full suite is not recorded as run, so CI is the check for the remaining tests under the new Jaribu version. The restatement matches the original task.
