# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 50ad935480e6c2b3d9f27ecc9db966fadbb36ed5..f3b887b412275e2c569a82283b9a989efe1e787d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/build-command.cs:74

Violation, now fixed in 9aeaf5954. The check judged everything in artifacts/packages, so packages left from an earlier version or a no-longer-packable project failed a correct local build, and a leftover with the current version could hide a project missing from the build list. Fix applied: BuildCommand.Handler calls PackageSetCheck.ClearPreviousPackages after restore and before the project loop. A test in promotion-03-package-set-verification.cs covers old, matching and unrelated files. work.md records two unchanged builds over a seeded beta.27 package, each producing all five packages, and the incorrect 'CI cleans first' sentence is corrected.

## Reviewer summary

Round 2 review of task 710 at f3b887b41: M1 is fixed, there are no new findings, and the disposition is clean.

`dev build` now deletes the top-level .nupkg files in artifacts/packages after restore and before the project loop. The comparison therefore sees only what this build produced. An old-version package no longer fails a correct build, and a leftover with the current version no longer hides a project missing from the build list. The green-key carry path still compares downloaded packages without deleting them first.

A new test covers the cleanup: old and matching packages are removed, an unrelated file is kept, and a missing folder is accepted. The recorded results say a build seeded with the beta.27 DevCli package, run twice with unchanged inputs, produced all five packages both times. The incorrect 'CI cleans first' sentence in work.md is corrected. The restatement matches the task, so there is no misread to record.

I ran no build, tests or audit. I read the fix commit, its call sites, the MSBuild packing settings and the test compile lists. The record covers the three devcli test files run singly, not the multi-mode CI suite. By reading, every service file the new helper needs is already in that suite's compile list; CI will confirm it.

I added the review disposition to Results in work.md and left it unstaged for the host.
