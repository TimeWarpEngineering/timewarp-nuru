# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 07368cec6368cc95fa972f102c44f92009a71c2b..acf3a69b16f8330d3fdb2802b500194529486cc4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Packages.props:39

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.27 to 4.0.0-beta.28, but the task 570 proof was not recaptured. The comment directly above the pin (lines 36-38) says the committed capture came from beta.27 and that a bump means rerunning proof/capture.sh. Trigger (produced): the audit --fix bump in commit b7ade8e54. That commit touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof, and work.md records no capture run. Tasks 636 and 639 both reran the capture for the same kind of bump. Impact: calc.cs now builds against beta.28 while the props comment, calc.cs, capture.sh and readme.md all say beta.27, and nothing shows the proof still passes on the pinned package. The proof runfile is the pin's only consumer, and no recorded gate is shown to cover it. Fix: keep the beta.28 pin. Run kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh and expect 8 PASS and 0 FAIL. Commit any changes under proof/capture/. Update the version notes to beta.28 in the Directory.Packages.props comment, the calc.cs header, the capture.sh header and readme.md (version, history line, and the newest-on-nuget.org date). Record the run in work.md under Results. Recurrence: a dev-CLI audit check could compare the pin with the version named in the proof files (proposed, not needed for this fix).

## Reviewer notes

Reviewed the full product diff (.editorconfig, Directory.Packages.props, source/Directory.Build.props), the task and work.md, the analyzer package references, and the consumer of the bumped TimeWarp.Nuru pin.

The ceiling is correct. It uses the exact ID Microsoft.CodeAnalysis.CSharp under [ganda.audit], and the other settings are unchanged. The host coupling is real: timewarp-nuru-analyzers.csproj references the package, and the props comment says it is not packed and the consumer's compiler supplies it.

One targeted command checked the suspicion that the ceiling is not read from a linked worktree, since work.md says Ganda beta.40 resolved to origin-home: `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --no-cache --dry-run`. It printed CSharp selected 5.12.0 and deferred 5.13.0, and still offered CodeStyle and Analyzers 5.13.0, so the recorded smoke step works here.

The Jaribu beta.25, TimeWarp.Nuru beta.28 and source version beta.29 changes are the audit baseline the task requires. v4.0.0-beta.28 is a published release, so beta.29 is the next version. The recorded build, multi-mode, standalone and audit results cover b7ade8e54, and later commits touch only kanban files. The goal restatement matches the task.

One finding: M1, the proof pin was bumped without the recapture its comment requires.
