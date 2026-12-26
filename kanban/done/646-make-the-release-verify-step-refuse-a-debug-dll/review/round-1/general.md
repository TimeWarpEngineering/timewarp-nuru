# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2c3e368ef3c884546db7c8c2aeeda1faafacd6b6..de21df3bc0c7061af641e1f2fa57f757cf65a614
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:233

Opportunity, documentation drift. Step 5/6 says the verify step compares only file names and lists one abort. The step now also opens every packed DLL and aborts with "downloaded packages contain Debug or unoptimized assemblies" (tools/dev-cli/endpoints/workflow-command.release.cs:286-296). Trigger (produced): the next Nuru release. TimeWarp.Nuru.Search bundles Debug builds of TimeWarp.Builder and timewarp-amuru, as work.md records. Impact: the guide says a reader can release from this document alone, but that reader meets a refusal it does not mention, after the tag and GitHub Release are already public. Re-running CI on the same commit does not help, because the pinned dependency is the cause. Fix: extend Step 5/6 with the DLL check, its abort text and the remedy: take a Release build of the named dependency, or fix the project's own configuration, then bump the version, because the tag pins the old commit. Recurrence: none automated; the guide is hand-written.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity, documentation drift. The change adds NupkgLayoutCheck.FindDebugAssemblies to the shipped DevCli content and makes ReadAssemblyBuildInfo return null for a native DLL, but neither migration-notes.md nor the Unreleased section of changelog.md mentions it. Trigger (produced): repositories such as timewarp-builder, timewarp-ganda and timewarp-terminal keep their own release pipeline and call CiRunPromotion.VerifyPackageSet from it. After a DevCli update they have the new check but nothing calls it. Impact: a consumer can assume its releases are protected when they are not, and the task's constraint (Release packages first, or the next release is refused) is recorded only in the kanban folder. Fix: add a short migration note headed "Next release after 4.0.0-beta.31" that says to call FindDebugAssemblies on the downloaded .nupkg paths in the verify step, that Release packages must come first, and that ReadAssemblyBuildInfo can now return null. Add one changelog line for 646. Recurrence: task 647 moves the pipeline into DevCli, which removes the manual call.

## Reviewer notes

Reviewed the full diff against master, the callers of NupkgLayoutCheck in this repository and the sibling repositories, the task and its source recommendation T33 in the Amuru review, the recorded Results, and the release guide.

Correctness: the gate runs after the package-set match and before the push, on the same downloaded files that are pushed. It matches .dll without regard to case, covers analyzers, build, tools and lib folders, and reports every failure before aborting. A DLL is refused when its configuration is Debug or the disable-optimizations flag is set, so an optimized third-party DLL with no configuration attribute passes. A native DLL returns null and is skipped, while the existing single-assembly gate still throws if its target is not managed. A corrupt DLL throws, which also stops the release.

Consumers: contracts, dev-tools, mediator and pele call only FindMissing, so the nullable return breaks no caller.

Tests: the five cases cover the pass and refuse paths, a later package, an analyzer with an upper-case extension, an unoptimized Release DLL and a native image. No existing assertion was loosened.

Placement: the shared check is in DevCli and only Nuru's own pipeline calls it. That fits, because task 647 depends on this one and moves the pipeline into DevCli.

Conclusion: no code findings. Two documentation gaps are open, M1 and M2.
