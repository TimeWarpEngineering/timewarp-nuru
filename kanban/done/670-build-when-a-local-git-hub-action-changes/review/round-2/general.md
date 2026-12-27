# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 720aab49b86f45c5f460686b4a5cb01f1cf7c351..4ebc225bed32528859e726b95addfd1c37b8eb67
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/readme.md:223

Opportunity (documentation drift). The packaged DevCli readme said the rule was ganda's, "ported exactly", and that local GitHub actions skip the build. Fixed in de62ae15f: line 223 says DevCli extends ganda's rule to cover local GitHub actions, the table row at line 227 lists .github/actions/** as "build, always", and lines 255-257 name .github/actions/ among the paths nonBuildPaths cannot make non-build. All three match the classifier.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:77

Opportunity. The changed default had no release or migration note. Fixed in de62ae15f: the changelog has an Unreleased entry (670) saying local GitHub actions always build and nonBuildPaths cannot exclude them, and source/timewarp-nuru-devcli/migration-notes.md:7-8 says .github/actions can be removed from pullRequestBuild.buildPaths after upgrading.

## Reviewer notes

I reviewed the changes since round 1 (720aab49b to 4ebc225be): the changelog, the DevCli readme, the migration notes and the kanban files. No source or test file changed in that range.

M1 and M2: I compared each corrected statement with the classifier. The check for workflows and local actions runs before the protected roots, the repository's buildPaths, the default skip list and nonBuildPaths. So "build, always" is correct, and so is the migration note that an entry of .github/** in nonBuildPaths has no effect on local actions. Removing a .github/actions entry from buildPaths is safe for the same reason.

Other text: a search of tracked files outside kanban found no remaining statement of the old rule. The migration notes also moved one XML example inline to stay within the audit's 500-line limit. The instruction and its content are unchanged.

Record: the fix-pass results in work.md cover the build, both test files and the audit rerun. The restated goal matches the task. The only targeted command beyond reading was a read-only git merge-tree against the local origin/master, to check whether master's changelog edits conflict with this branch. They do not.

Conclusion: both findings are fixed and there are no new ones.
