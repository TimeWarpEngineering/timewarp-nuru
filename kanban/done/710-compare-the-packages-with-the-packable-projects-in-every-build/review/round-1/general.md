# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7b470b65328a009c11287b8b1944ad9a0445ab50..50ad935480e6c2b3d9f27ecc9db966fadbb36ed5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tools/dev-cli/endpoints/build-command.cs:99

Violation. The new check judges everything in artifacts/packages, not what this build produced, so leftover packages fail a correct local build. Trigger (produced): run `./bin/dev build` in a checkout built before a version bump or before a project stopped being packable. `ls ../master/artifacts/packages` shows TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg and TimeWarp.Nuru.Analyzers.4.0.0-beta.32.nupkg today; the task 716, 725 and 727 worktrees also hold the Analyzers package, which task 708 made non-packable. VerifyPackageSet lists every such file as unexpected, and BuildCommand throws. `dev clean` does not help: RepoCleanService (read in timewarp-amuru master) deletes only bin and obj directories, never artifacts/packages. The work.md line 'CI cleans first' is therefore also wrong as the reason CI is safe; CI is safe because the runner starts from a fresh checkout. Impact: after every version bump, `dev build` fails in any previously built worktree until someone deletes files by hand. In the other direction, a leftover file with the current version hides a project dropped from the build list, which is the case RR-ci-tool-08 asks this check to catch. Fix: in BuildCommand.Handler, delete the *.nupkg files in artifacts/packages before the project loop, so the check sees only this build's output. Confirm that a second build with unchanged inputs still repacks all five packages, because source/Directory.Build.props says MSBuild skips packing when inputs are unchanged. Correct the work.md sentence and record a rebuild over an old-version package. Recurrence: put the delete step in a small helper beside PackageSetCheck and test it with a temporary folder that holds an old-version package.

## Reviewer notes

Reviewed the full diff against the merge base with master: build-command.cs, workflow-command.cs, workflow-command.green-key.cs, the new package-set-check.cs, and the lambda rename in promotion-03. Also read the code they reach: VerifyPackageSet, PackableProjectService, the workflow build stage and its layout gate, the packaging props, the dev-cli service registration, and RepoCleanService.

Spec: the restatement matches the card. The finding was confirmed before editing with a probe project, the comparison is in the build stage, and the ordered build list is kept. Nothing touches a release.

Correctness: PackageSetCheck is a faithful move of the old CarriedSetMismatchAsync, so green-key carry behaves as before. IPackableProjectService is registered in the dev CLI, and the one direct construction of BuildCommand.Handler was updated. In CI the exception stops the build stage before upload. An empty project set or an unreadable version fails closed. The defect is M1: local builds do not start from an empty package folder, so leftover packages fail a correct build or hide a missing one.

Recorded gates: work.md records a passing build with five packages, a failing build with one missing and one unexpected package, 5 + 4 + 23 passing tests, and an audit with 0 failures. That covers the change except for rebuilding over older packages, which M1 asks for. PackageSetCheck itself has no direct automated test; its comparison is covered by promotion-03. The lambda rename resolves TWA0023 and weakens no assertion.
