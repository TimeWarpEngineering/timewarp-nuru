# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7b470b65328a009c11287b8b1944ad9a0445ab50..50ad935480e6c2b3d9f27ecc9db966fadbb36ed5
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
- Location: tools/dev-cli/endpoints/build-command.cs:99

Violation. The new check judges everything in artifacts/packages, not what this build produced, so leftover packages fail a correct local build. Trigger (produced): run `./bin/dev build` in a checkout built before a version bump or before a project stopped being packable. `ls ../master/artifacts/packages` shows TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg and TimeWarp.Nuru.Analyzers.4.0.0-beta.32.nupkg today; the task 716, 725 and 727 worktrees also hold the Analyzers package, which task 708 made non-packable. VerifyPackageSet lists every such file as unexpected, and BuildCommand throws. `dev clean` does not help: RepoCleanService (read in timewarp-amuru master) deletes only bin and obj directories, never artifacts/packages. The work.md line 'CI cleans first' is therefore also wrong as the reason CI is safe; CI is safe because the runner starts from a fresh checkout. Impact: after every version bump, `dev build` fails in any previously built worktree until someone deletes files by hand. In the other direction, a leftover file with the current version hides a project dropped from the build list, which is the case RR-ci-tool-08 asks this check to catch. Fix: in BuildCommand.Handler, delete the *.nupkg files in artifacts/packages before the project loop, so the check sees only this build's output. Confirm that a second build with unchanged inputs still repacks all five packages, because source/Directory.Build.props says MSBuild skips packing when inputs are unchanged. Correct the work.md sentence and record a rebuild over an old-version package. Recurrence: put the delete step in a small helper beside PackageSetCheck and test it with a temporary folder that holds an old-version package.

## Reviewer summary

Round 1 review of task 710 at 50ad93548: one open bug, so this needs a fix pass.

The core of the change is right. `dev build`, and the CI build stage that calls it, now compares the files in artifacts/packages with the packable projects MSBuild reports. The green-key carry path uses the same check, and the hand-written build list is kept as the card asks. The restatement matches the card, so there is no misread to record.

M1 (bug): the check also fails on packages left over from earlier builds. Nothing deletes them: `dev build` does not, and `dev clean` removes only bin and obj. The master checkout currently holds TimeWarp.Nuru.Analyzers.4.0.0-beta.32.nupkg and TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg, so `dev build` there will fail once this merges, although the build is correct. Every version bump in a worktree that has already been built hits the same failure. A leftover file with the current version also hides a missing project locally. The fix is to delete the old .nupkg files before building.

I ran no build, tests or audit. I read the diff, the call sites, the RepoCleanService source on timewarp-amuru master, and the package folders of the sibling worktrees. The recorded results cover the missing and unexpected cases, 32 passing devcli tests, and an audit with 0 failures. They do not cover a rebuild over older packages. CI is not affected, because its runners start from a fresh checkout.

## Reviewer detail

fix pass needed for open findings M1
