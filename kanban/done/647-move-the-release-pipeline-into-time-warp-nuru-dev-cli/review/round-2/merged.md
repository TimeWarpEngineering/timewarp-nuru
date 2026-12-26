# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3565d6de09ba1d8f7101348e325a7b2c75ed82a1..5195d6c314dcb73c8fb3499138bbbbca4d267567
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 2 | 2 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:193

Violation. The shipped DevCli content did not compile in the consumer check (CS0103 on JsonSerializer). Fixed: the call now uses the full name System.Text.Json.JsonSerializer. I confirmed it with a targeted consumer-check build that also compiled release/*.cs, which finished with no warnings or errors.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs:19

Violation. Every consumer compiled ReleasePipeline but nothing in the shipped content constructed it, which would trip CA1812. Fixed: the pipeline moved to the opt-in content/any/release/ folder, and the run lookup is now the static CiRunLookup in services/. tools/dev-cli and the devcli tests compile the folder explicitly. CA1812 was not suppressed, .gitignore re-includes the folder, and the package glob covers it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:52

Violation. The feed and notify options had no test. Fixed: two tests call PushAndNotifyAsync with two packages and a temporary folder as the feed. One asserts that notify runs once, with the projects and version, after both packages are in the feed. The other asserts that a failed second push throws and skips notify.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/647-move-the-release-pipeline-into-time-warp-nuru-dev-cli/work.md:47

Violation. The dry-run proof was ticked but the recorded run stopped at the master-only guard. Fixed: work.md now records a run of this branch's binary on the clean, synced master worktree. It selected CI run 51905900324 for a1c154d through the typed lookup, then the attestation guard refused with NoNote. That covers the part of dev release this change touched. No tag or release was created.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:5

Opportunity. The move lost the Design rationale and left stale references. Fixed: all three release files have Design regions, including the feed and notify contract, and every stale reference round 1 named is corrected. One further stale reference that round 1 did not name is listed as M9.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity. Documentation drift and a leftover JSON type. Fixed: the readme has rows for ReleasePipeline and WorkflowStageSpan, and the migration notes show the Compile line, the constructor call and the callback contract. The List<CiRunSummary> registration and its test cases are gone, and release-04-pipeline.cs covers the typed run projection now in use.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:70

Opportunity. The CI consumer check no longer compiles the release pipeline. Trigger (produced): the fix for M2 moved the files from services/, which the shipped props compile, to the opt-in release/ folder, and the check's opt-in list has only build/, test/ and test-runners/. The recorded passing consumer check therefore does not cover the file that failed in M1. Impact: a later edit that relies on one of tools/dev-cli's extra global usings, or that breaks a newer TimeWarp.SourceGenerators rule, passes here and fails in the repositories that adopt the pipeline. The code is fine today. I ran `dotnet build tests/devcli-consumer-check` with release/*.cs and a class constructing ReleasePipeline added from a temporary targets file, because I suspected it might not compile, and it built with no warnings or errors. Fix: add `<Compile Include="$(NuruDevCliContentDirectory)release/*.cs" />` to that ItemGroup, and add a small file in the check that constructs ReleasePipeline with feed and notifyAsync and calls RunAsync, as the migration notes show. Update the ItemGroup comment, rerun the check and record it in work.md. Do not suppress CA1812. Recurrence: the consumer check itself. Task 645 did the same for its opt-in commands.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:10

Opportunity. The Unreleased section has no entry for this change. Trigger (produced): the previous DevCli content additions, 645 and 646, each have an entry there, and the 646 entry still tells custom release pipelines to enable the Debug DLL check themselves. Impact: the repositories meant to delete their own pipeline copies will not see in the release's changelog that a shared one exists. Fix: add one DevCli line under Added for the opt-in ReleasePipeline (647), naming the configurable feed and the notify callback, and link to source/timewarp-nuru-devcli/migration-notes.md.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/release-guard.cs:24

Opportunity. Stale reference in a shipped Design region. It says LocateRunStatus is in ci-run-promotion.cs and TagPinStatus and AncestorCheckStatus are in workflow-command.cs. Trigger (produced): this task moved all three enums, and they are now in release/release-pipeline.publish.cs. Impact: a reader following the precedent looks in the wrong files, and consumers do not have this repo's workflow-command.cs. Fix: name ReleasePipeline's LocateRunStatus, TagPinStatus and AncestorCheckStatus instead.

## Reviewer summary

I reviewed the fix commit 500155897 (HEAD 5195d6c31) against round 1. All six earlier findings, M1 to M6, are fixed. The release pipeline is now opt-in under `content/any/release/`, and `dev release` and the pipeline share a static `CiRunLookup`. The push and notify step has success and failure tests against a local feed. The recorded dry run on master got through live CI run selection, then stopped at the attestation guard. The Design notes, readme and adoption steps are in place.

Three small findings are open, so this needs one more fix pass:
- **M7 (suggestion):** moving the pipeline out of `services/` also moved it out of the CI consumer check, the check that caught M1. Nothing now compiles the release sources the way a consumer does.
- **M8 (suggestion):** the changelog has no entry for this change.
- **M9 (nit):** a comment in `release-guard.cs` still points at the old location of two types.

I ran one targeted check for M7: `dotnet build tests/devcli-consumer-check`, with the release sources and a class that constructs `ReleasePipeline` added from a temporary folder. It built with no warnings or errors, so the shipped code compiles for consumers today and M7 is only a missing guard. The first attempt failed because of a mistake in my own probe class. I did not run the full build, test suite, audit or hooks; those rest on the implementer's record and CI.

The goal restatement still matches the task, so there is no misread. I added a round 2 note to `work.md` and left it unstaged. There is no disposition yet, because findings are open. My temporary folder `/tmp/r647.ohb4` is still there: a command that included its removal was denied. It holds only the two probe files and can be deleted.

## Reviewer detail

fix pass needed for open findings M7, M8, M9
