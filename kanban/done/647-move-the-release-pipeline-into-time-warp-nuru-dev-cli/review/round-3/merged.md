# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 5195d6c314dcb73c8fb3499138bbbbca4d267567..c94a9f5b6e3c2563b5164d33a38b6fc3963dad2e
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:193

Violation. The shipped DevCli content did not compile in the consumer check (CS0103 on JsonSerializer). Fixed in round 2: the call uses the full name System.Text.Json.JsonSerializer. The consumer check now compiles this file, so a repeat would fail CI.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs:19

Violation. Every consumer compiled ReleasePipeline but nothing in the shipped content constructed it, which would trip CA1812. Fixed in round 2: the pipeline is opt-in under content/any/release/, the run lookup is the static CiRunLookup in services/, and CA1812 was not suppressed.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:52

Violation. The feed and notify options had no test. Fixed in round 2: tests push two packages to a temporary folder feed and check that notify runs once after all pushes, and that a failed push throws and skips notify.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/647-move-the-release-pipeline-into-time-warp-nuru-dev-cli/work.md:50

Violation. The dry-run proof was ticked but the recorded run stopped at the master-only guard. Fixed in round 2: work.md records a run on clean, synced master that selected CI run 51905900324 through the typed lookup before the attestation guard refused with NoNote. No tag or release was created.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:5

Opportunity. The move lost the Design rationale and left stale references. Fixed in round 2: all three release files have Design regions, including the feed and notify contract, and the references round 1 named are corrected.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity. Documentation drift and a leftover JSON type. Fixed in round 2: the readme and migration notes cover adoption, and the unused List<CiRunSummary> registration and its test cases are gone.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:60

Opportunity. The CI consumer check did not compile the opt-in release pipeline. Fixed: the project includes release/*.cs, and the new release-workflow.cs constructs ReleasePipeline with feed and notifyAsync and calls RunAsync, matching the migration notes. CA1812 stays on, the ItemGroup comment is updated, and work.md records a passing consumer build.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:11

Opportunity. The Unreleased section had no entry for this change. Fixed: an Added line names the opt-in ReleasePipeline (647), the configurable feed and the notification callback, and links to the migration notes.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/release-guard.cs:24

Opportunity. A shipped Design region pointed at the old location of three enums. Fixed: it names LocateRunStatus, TagPinStatus and AncestorCheckStatus in release/release-pipeline.publish.cs, where all three are declared.

## Reviewer summary

I reviewed the third fix pass (product commit 5bd6c5dce, HEAD c94a9f5b6) against round 2. M7, M8 and M9 are fixed, M1 to M6 stay fixed, and I found nothing new. The disposition is clean after three rounds: 4 bugs, 4 suggestions and 1 nit, all fixed.

- M7: the CI consumer check now compiles the opt-in release sources, plus a small file that builds ReleasePipeline with a feed and a notify callback, as the migration notes show. No analyzer rule was suppressed.
- M8: the changelog has an Unreleased entry that links to the adoption steps.
- M9: the comment in release-guard.cs now names the file that holds all three enums.

I ran no build, test or audit this round. The implementer's record covers the change: the build and the consumer check passed with no warnings or errors, and the audit passed 44 checks. CI has not been checked here.

The goal restatement still matches the task, so there is no misread. I added the round 3 result and disposition to work.md and left it unstaged for the host.

Two things to know. The recorded `dev release --dry-run` on master selected the live CI run, then stopped at the attestation guard because that commit has no attestation note, so a full target preview has not been seen. My round 2 temporary folder /tmp/r647.ohb4 is still there and can be deleted.
