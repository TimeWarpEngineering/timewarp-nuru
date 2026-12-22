# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 07368cec6368cc95fa972f102c44f92009a71c2b..acf3a69b16f8330d3fdb2802b500194529486cc4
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
- Location: Directory.Packages.props:39

Violation. The TimeWarp.Nuru proof pin moved from 4.0.0-beta.27 to 4.0.0-beta.28, but the task 570 proof was not recaptured. The comment directly above the pin (lines 36-38) says the committed capture came from beta.27 and that a bump means rerunning proof/capture.sh. Trigger (produced): the audit --fix bump in commit b7ade8e54. That commit touches nothing under kanban/done/570-capture-nururouteexample-proof-sample/proof, and work.md records no capture run. Tasks 636 and 639 both reran the capture for the same kind of bump. Impact: calc.cs now builds against beta.28 while the props comment, calc.cs, capture.sh and readme.md all say beta.27, and nothing shows the proof still passes on the pinned package. The proof runfile is the pin's only consumer, and no recorded gate is shown to cover it. Fix: keep the beta.28 pin. Run kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh and expect 8 PASS and 0 FAIL. Commit any changes under proof/capture/. Update the version notes to beta.28 in the Directory.Packages.props comment, the calc.cs header, the capture.sh header and readme.md (version, history line, and the newest-on-nuget.org date). Record the run in work.md under Results. Recurrence: a dev-CLI audit check could compare the pin with the version named in the proof files (proposed, not needed for this fix).

## Reviewer summary

Round 1 found one open bug, so this goes back for a fix pass. The Roslyn ceiling itself is correct.

**What works:** `.editorconfig` caps only `Microsoft.CodeAnalysis.CSharp`, by exact ID, and no other setting changed. I ran one targeted command to check that the ceiling is read from this linked worktree, because `work.md` says Ganda resolved the worktree to origin-home: `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --no-cache --dry-run`. It selected CSharp 5.12.0 and deferred 5.13.0. CodeStyle and Analyzers can still move to 5.13.0. NetAnalyzers and BannedApiAnalyzers are current.

**The bug (M1):** the audit fix moved the TimeWarp.Nuru proof pin from beta.27 to beta.28. The comment on that pin says a bump means rerunning the task 570 `proof/capture.sh`. That was not done, and the proof files still name beta.27.

**Recorded gates:** I did not rerun the build, tests or audit. `work.md` records them passing on b7ade8e54: build with 0 warnings and errors, 2,482 multi-mode tests passed with 7 skipped, 56 standalone files with no failures, and audit 45 passed. Only kanban files changed after that commit.

The implementer's goal restatement matches the task, so I recorded no misread. I changed no files.

## Reviewer detail

fix pass needed for open findings M1
