# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 50ad935480e6c2b3d9f27ecc9db966fadbb36ed5..f3b887b412275e2c569a82283b9a989efe1e787d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/build-command.cs:74

Violation, now fixed in 9aeaf5954. The check judged everything in artifacts/packages, so packages left from an earlier version or a no-longer-packable project failed a correct local build, and a leftover with the current version could hide a project missing from the build list. Fix applied: BuildCommand.Handler calls PackageSetCheck.ClearPreviousPackages after restore and before the project loop. A test in promotion-03-package-set-verification.cs covers old, matching and unrelated files. work.md records two unchanged builds over a seeded beta.27 package, each producing all five packages, and the incorrect 'CI cleans first' sentence is corrected.

## Reviewer notes

Reviewed the delta since round 1 (fix commit 9aeaf5954 plus the kitchen commits) and the code it reaches: BuildCommand, PackageSetCheck, the green-key carry path, the CI build stage call, source/Directory.Build.props, nuget.config and the two test compile lists. The delete runs after restore, and nuget.config lists only nuget.org, so restore does not depend on the deleted files. It matches only top-level *.nupkg files and accepts a missing folder. The carry path calls only the comparison, so downloaded packages are not deleted before they are checked. PropsVersionReader, IPackableProjectService and CiRunPromotion, which the helper needs, are in both test compile lists. The recorded validation covers the rebuild case that round 1 asked for. The missing-project case was recorded before the cleanup was added, and the comparison logic has not changed since. The restatement matches the task. M1 is fixed and there are no new findings.
