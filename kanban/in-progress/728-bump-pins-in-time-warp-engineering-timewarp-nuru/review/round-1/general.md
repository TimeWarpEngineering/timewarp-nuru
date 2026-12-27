# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 395770aa64ea3edacaced34b1f2c6c64eeaf72ad..b452208228bb6be6c264c81e67c6079fd2224225
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity (documentation drift). The release docs still give 3.0.0-beta.19 as the minimum Amuru version, but this change raises the DevCli dependency to 3.0.0-beta.20. The same stale minimum is at changelog.md:88 under Unreleased. Trigger (produced): a repo follows the migration note, pins TimeWarp.Amuru or TimeWarp.Amuru.Tools directly at beta.19, and upgrades to DevCli 4.0.0-beta.33. Its built nuspec requires beta.20 for both. Impact: restore fails with NU1605, the failure the note is meant to prevent. The docs describe this release: the newest Nuru tag is v4.0.0-beta.31 and no beta.32 tag exists. Fix: change 3.0.0-beta.19 to 3.0.0-beta.20 at migration-notes.md:24 and changelog.md:88. Leave the Terminal minimum at 2.0.0-beta.11, which is still correct. Recurrence: a test or audit check could compare the documented minimum versions with Directory.Packages.props; none was found, and it is not needed for this task.

## Reviewer notes

Reviewed the three changed product lines against the task and the implementer's restatement, then the consumers of those values. Both Amuru pins and the version match the task, and the restatement is accurate. The Amuru pins are held centrally, and a search outside kanban found no other package reference left at beta.19. The TimeWarp.Nuru pin at 4.0.0-beta.31 is deliberate: its comment says it serves only a proof runfile for the published package. The existing DevCli beta.33 package manifest shows version 4.0.0-beta.33 and both Amuru dependencies at beta.20, which agrees with the recorded results. The upstream release exists. The recorded validation covers the build, the package manifest and the audit, and leaves the full test suite to CI. The one problem is documentation: the unreleased changelog entry and the DevCli migration notes still state beta.19 as the minimum (M1). No correctness bugs found.
