# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 53c41c19c7b94e50ccb457bd52e98642a6087546..720aab49b86f45c5f460686b4a5cb01f1cf7c351
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/readme.md:223

Opportunity (documentation drift). The readme packed into the TimeWarp.Nuru.DevCli package still describes the old rule. Trigger (produced): anyone reading "The rule" to learn whether a change to .github/actions/** builds. Line 223 says the rule is ganda's WorkflowChangeFilter.RequiresBuild, "ported exactly", which is no longer true. The table row at line 227 lists only .github/workflows/** as build, so line 229 ("the rest of .github/**" skips) covers local actions. Lines 255-257 leave .github/actions/ out of the paths nonBuildPaths cannot make non-build. Impact: the shipped documentation says the opposite of what the classifier does, and repositories keep hand-written buildPaths entries they no longer need. Fix: say the rule extends ganda's, add .github/actions/** to the build row, and add .github/actions/ to the protected list. Recurrence: none needed beyond this edit; the classifier test already pins the behavior.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:9

Opportunity. The changed default in the shipped DevCli content has no release note. Trigger (produced): a repository takes the next DevCli version, and a pull request that changes only .github/actions/** now builds where it used to skip. The [Unreleased] section has no entry for this, although other DevCli behavior changes are listed there, and source/timewarp-nuru-devcli/migration-notes.md does not mention it. Impact: the task expects timewarp-architecture to delete its hand-written entry and ganda to update its parity list when they take this version, but nothing in the release tells them to. Fix: add one [Unreleased] changelog line (670) saying local GitHub actions always build and nonBuildPaths cannot exclude them, and a short migration note saying a .github/actions entry in pullRequestBuild.buildPaths can be deleted. Do not cut a release.

## Reviewer notes

I reviewed the full diff against the task, the restated goal, the classifier's rule order, the push filter in workflow.yml, the green-key manifest, dev.jsonc, and the DevCli package documentation.

Correctness: the check for .github/actions sits beside the one for workflows, ahead of the default non-build roots and the repository's nonBuildPaths, so no setting can override it. It matches whole path segments, so .github/actions-extra still skips. The tests cover the action file, the bare folder, a markdown file under a repository-wide .github/** exclusion, and the similarly named folder. The workflow uses ./.github/actions/setup-dotnet in five places, so the original problem was real.

Parity test: it reads only the paths-ignore block under push, fails if that list is empty, and compares it in sorted order with patterns built from the same private lists that IsExcluded uses. Both sides hold the same eight entries today. No check was weakened.

Scope: the Design comments in the changed source files match the code. The ganda and timewarp-architecture changes are correctly left until those repositories take the new version. The recorded gates cover the change, and I ran no commands beyond read-only inspection.

Conclusion: the code is correct. The packaged readme contradicts the new rule (M1), and the changed default has no release or migration note (M2).
