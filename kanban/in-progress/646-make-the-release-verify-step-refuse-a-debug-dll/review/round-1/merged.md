# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2c3e368ef3c884546db7c8c2aeeda1faafacd6b6..de21df3bc0c7061af641e1f2fa57f757cf65a614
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
- Location: documentation/developer/guides/releasing.md:233

Opportunity, documentation drift. Step 5/6 says the verify step compares only file names and lists one abort. The step now also opens every packed DLL and aborts with "downloaded packages contain Debug or unoptimized assemblies" (tools/dev-cli/endpoints/workflow-command.release.cs:286-296). Trigger (produced): the next Nuru release. TimeWarp.Nuru.Search bundles Debug builds of TimeWarp.Builder and timewarp-amuru, as work.md records. Impact: the guide says a reader can release from this document alone, but that reader meets a refusal it does not mention, after the tag and GitHub Release are already public. Re-running CI on the same commit does not help, because the pinned dependency is the cause. Fix: extend Step 5/6 with the DLL check, its abort text and the remedy: take a Release build of the named dependency, or fix the project's own configuration, then bump the version, because the tag pins the old commit. Recurrence: none automated; the guide is hand-written.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity, documentation drift. The change adds NupkgLayoutCheck.FindDebugAssemblies to the shipped DevCli content and makes ReadAssemblyBuildInfo return null for a native DLL, but neither migration-notes.md nor the Unreleased section of changelog.md mentions it. Trigger (produced): repositories such as timewarp-builder, timewarp-ganda and timewarp-terminal keep their own release pipeline and call CiRunPromotion.VerifyPackageSet from it. After a DevCli update they have the new check but nothing calls it. Impact: a consumer can assume its releases are protected when they are not, and the task's constraint (Release packages first, or the next release is refused) is recorded only in the kanban folder. Fix: add a short migration note headed "Next release after 4.0.0-beta.31" that says to call FindDebugAssemblies on the downloaded .nupkg paths in the verify step, that Release packages must come first, and that ReadAssemblyBuildInfo can now return null. Add one changelog line for 646. Recurrence: task 647 moves the pipeline into DevCli, which removes the manual call.

## Reviewer summary

Round 1 review of commit de21df3bc found no code bugs and two documentation gaps, so I am asking for a fix pass.

The release verify step now opens every DLL in every downloaded package before the push. It refuses any managed DLL that is marked Debug or built without optimization, and the error names the package and the DLL. The tests cover Release and Debug packages, an analyzer in a second package, a bundled dependency and a native DLL. The implementer's restatement matches the task, so there is no misread to record.

I did not run the build, tests or audit; I relied on the implementer's recorded results. I ran one targeted check, a read-only Python scan of cached and local packages for the Debug flag value 0x107, to confirm the refusal list and look for false refusals. It agreed with work.md for Amuru beta.18 and beta.19, Builder beta.3 and Nuru.Search beta.31, and the other Nuru packages in artifacts/packages were clean. I did not re-check the rest of the 79-package survey.

Open findings:
- M1: the release guide does not mention the new refusal or how to recover from it.
- M2: the changelog and the DevCli migration notes do not mention the new check.

Risks to know about:
- The next Nuru release will be refused until Builder and Amuru publish Release builds and Nuru takes them. Directory.Packages.props still pins Amuru 3.0.0-beta.18 and Builder 2.1.0-beta.3. The refusal comes after the tag and GitHub Release are public, so it would use up a version number. I found no Nuru task for that upgrade.
- Other repositories get the shared check with a DevCli update, but it does nothing until their own release pipeline calls it. Task 647 covers moving the pipeline into DevCli.

I added a review section to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1 M2
