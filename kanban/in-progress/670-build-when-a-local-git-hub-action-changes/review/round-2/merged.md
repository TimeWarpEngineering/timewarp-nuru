# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 720aab49b86f45c5f460686b4a5cb01f1cf7c351..4ebc225bed32528859e726b95addfd1c37b8eb67
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/readme.md:223

Opportunity (documentation drift). The packaged DevCli readme said the rule was ganda's, "ported exactly", and that local GitHub actions skip the build. Fixed in de62ae15f: line 223 says DevCli extends ganda's rule to cover local GitHub actions, the table row at line 227 lists .github/actions/** as "build, always", and lines 255-257 name .github/actions/ among the paths nonBuildPaths cannot make non-build. All three match the classifier.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:77

Opportunity. The changed default had no release or migration note. Fixed in de62ae15f: the changelog has an Unreleased entry (670) saying local GitHub actions always build and nonBuildPaths cannot exclude them, and source/timewarp-nuru-devcli/migration-notes.md:7-8 says .github/actions can be removed from pullRequestBuild.buildPaths after upgrading.

## Reviewer summary

Round 2 of task 670, at commit 4ebc225be: both earlier findings are fixed, I found nothing new, and the disposition is clean.

The fix pass changed only documentation: the DevCli readme, the DevCli migration notes and the changelog. The readme now says local GitHub actions always build and that `nonBuildPaths` cannot exclude them (M1). The changelog has an Unreleased entry for the new default, and the migration notes say a `.github/actions` entry in `buildPaths` can be removed (M2). I compared these statements with the classifier code and they match. The restated goal matches the task, so there is no misread to record.

I ran no build, tests or audit. The recorded fix-pass results cover the change: the build passed, the classifier tests passed, the green-key tests passed 21 of 21, and the audit passed on its rerun with 0 failures and 3 warnings. The first audit run rejected the migration notes at 503 lines. The implementer moved one XML example inline, which brings the file to exactly 500 lines, so the next entry added there will need a trim or a split.

The branch is 24 commits behind its base. A read-only trial merge with the local copy of origin/master showed no conflicts. I added the round 2 disposition to `## Results` in `work.md` and left it unstaged.

Still to do in other repositories once they take the new DevCli version: ganda updates its matching path list, and timewarp-architecture deletes its hand-written entry.
