# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 395770aa64ea3edacaced34b1f2c6c64eeaf72ad..b452208228bb6be6c264c81e67c6079fd2224225
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:24

Opportunity (documentation drift). The release docs still give 3.0.0-beta.19 as the minimum Amuru version, but this change raises the DevCli dependency to 3.0.0-beta.20. The same stale minimum is at changelog.md:88 under Unreleased. Trigger (produced): a repo follows the migration note, pins TimeWarp.Amuru or TimeWarp.Amuru.Tools directly at beta.19, and upgrades to DevCli 4.0.0-beta.33. Its built nuspec requires beta.20 for both. Impact: restore fails with NU1605, the failure the note is meant to prevent. The docs describe this release: the newest Nuru tag is v4.0.0-beta.31 and no beta.32 tag exists. Fix: change 3.0.0-beta.19 to 3.0.0-beta.20 at migration-notes.md:24 and changelog.md:88. Leave the Terminal minimum at 2.0.0-beta.11, which is still correct. Recurrence: a test or audit check could compare the documented minimum versions with Directory.Packages.props; none was found, and it is not needed for this task.

## Reviewer summary

The change does what the task asks. TimeWarp.Amuru and TimeWarp.Amuru.Tools move from 3.0.0-beta.19 to 3.0.0-beta.20, and the Nuru version moves from 4.0.0-beta.32 to 4.0.0-beta.33. The implementer's restatement matches the task, so there is no misread to record.

One suggestion is open (M1). The unreleased changelog entry and the DevCli migration notes still tell consumers that Amuru 3.0.0-beta.19 is enough. The built DevCli beta.33 package requires beta.20, so both lines become wrong with this pull request. The fix is one version number in each file.

Checks: I read the diff, the recorded results and the manifest inside the existing beta.33 DevCli package, which lists both Amuru dependencies at beta.20. The upstream Amuru v3.0.0-beta.20 release exists on GitHub, and both packages are in the local NuGet cache. I ran no build, tests or audit. The implementer recorded a clean build and a passing audit, and left the full test suite to CI. No pull request exists yet, so there is no CI result to report.

I added the round 1 outcome to the Results section of work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
