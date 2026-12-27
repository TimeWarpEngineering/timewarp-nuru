# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 53c41c19c7b94e50ccb457bd52e98642a6087546..720aab49b86f45c5f460686b4a5cb01f1cf7c351
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/readme.md:223

Opportunity (documentation drift). The readme packed into the TimeWarp.Nuru.DevCli package still describes the old rule. Trigger (produced): anyone reading "The rule" to learn whether a change to .github/actions/** builds. Line 223 says the rule is ganda's WorkflowChangeFilter.RequiresBuild, "ported exactly", which is no longer true. The table row at line 227 lists only .github/workflows/** as build, so line 229 ("the rest of .github/**" skips) covers local actions. Lines 255-257 leave .github/actions/ out of the paths nonBuildPaths cannot make non-build. Impact: the shipped documentation says the opposite of what the classifier does, and repositories keep hand-written buildPaths entries they no longer need. Fix: say the rule extends ganda's, add .github/actions/** to the build row, and add .github/actions/ to the protected list. Recurrence: none needed beyond this edit; the classifier test already pins the behavior.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:9

Opportunity. The changed default in the shipped DevCli content has no release note. Trigger (produced): a repository takes the next DevCli version, and a pull request that changes only .github/actions/** now builds where it used to skip. The [Unreleased] section has no entry for this, although other DevCli behavior changes are listed there, and source/timewarp-nuru-devcli/migration-notes.md does not mention it. Impact: the task expects timewarp-architecture to delete its hand-written entry and ganda to update its parity list when they take this version, but nothing in the release tells them to. Fix: add one [Unreleased] changelog line (670) saying local GitHub actions always build and nonBuildPaths cannot exclude them, and a short migration note saying a .github/actions entry in pullRequestBuild.buildPaths can be deleted. Do not cut a release.

## Reviewer summary

I reviewed task 670 at commit 720aab49b and found no bugs, but two documentation suggestions need a fix pass. The classifier now builds for `.github/actions` and everything under it. The check runs before the default skip list and before any repository setting, so `nonBuildPaths` cannot undo it. The new test compares the workflow's push `paths-ignore` list with the green-key manifest, and I confirmed by reading that both hold the same eight entries. The restated goal matches the task, so there is no misread to record.

M1: the readme packed into TimeWarp.Nuru.DevCli still says local actions skip the build. M2: the changelog and migration notes do not mention the new default, so other repositories will not learn that they can delete their own entry.

I ran no build, tests or audit. The recorded results cover the change: the build passed, the classifier tests passed 24 of 24, the green-key tests passed 21 of 21, and the audit had 0 failures and 2 warnings. The branch is 20 commits behind master, but master has not changed the GitHub workflow, DevCli or DevCli test files this task touches. I added a review section to `## Results` in `work.md` and left it unstaged. The ganda and timewarp-architecture follow-ups wait for the new DevCli version, as the task says.

## Reviewer detail

fix pass needed for open findings M1, M2
