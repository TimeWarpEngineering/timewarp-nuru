# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 5195d6c314dcb73c8fb3499138bbbbca4d267567..c94a9f5b6e3c2563b5164d33a38b6fc3963dad2e
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:193

Violation. The shipped DevCli content did not compile in the consumer check (CS0103 on JsonSerializer). Fixed in round 2: the call uses the full name System.Text.Json.JsonSerializer. The consumer check now compiles this file, so a repeat would fail CI.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs:19

Violation. Every consumer compiled ReleasePipeline but nothing in the shipped content constructed it, which would trip CA1812. Fixed in round 2: the pipeline is opt-in under content/any/release/, the run lookup is the static CiRunLookup in services/, and CA1812 was not suppressed.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:52

Violation. The feed and notify options had no test. Fixed in round 2: tests push two packages to a temporary folder feed and check that notify runs once after all pushes, and that a failed push throws and skips notify.

### M4 — Severity: bug — Status: fixed

- Location: kanban/in-progress/647-move-the-release-pipeline-into-time-warp-nuru-dev-cli/work.md:50

Violation. The dry-run proof was ticked but the recorded run stopped at the master-only guard. Fixed in round 2: work.md records a run on clean, synced master that selected CI run 51905900324 through the typed lookup before the attestation guard refused with NoNote. No tag or release was created.

### M5 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:5

Opportunity. The move lost the Design rationale and left stale references. Fixed in round 2: all three release files have Design regions, including the feed and notify contract, and the references round 1 named are corrected.

### M6 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity. Documentation drift and a leftover JSON type. Fixed in round 2: the readme and migration notes cover adoption, and the unused List<CiRunSummary> registration and its test cases are gone.

### M7 — Severity: suggestion — Status: fixed

- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:60

Opportunity. The CI consumer check did not compile the opt-in release pipeline. Fixed: the project includes release/*.cs, and the new release-workflow.cs constructs ReleasePipeline with feed and notifyAsync and calls RunAsync, matching the migration notes. CA1812 stays on, the ItemGroup comment is updated, and work.md records a passing consumer build.

### M8 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity. The Unreleased section had no entry for this change. Fixed: an Added line names the opt-in ReleasePipeline (647), the configurable feed and the notification callback, and links to the migration notes.

### M9 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/release-guard.cs:24

Opportunity. A shipped Design region pointed at the old location of three enums. Fixed: it names LocateRunStatus, TagPinStatus and AncestorCheckStatus in release/release-pipeline.publish.cs, where all three are declared.

## Reviewer notes

I reviewed the delta 5195d6c31..c94a9f5b6, which is product commit 5bd6c5dce plus kitchen commits, and rechecked the three open findings against the code and the fix pass 3 record in work.md. The consumer check compiles the release folder and uses the documented constructor and RunAsync call; the argument names and types match ReleasePipeline's signature. The changelog entry agrees with the code and links to the adoption steps. The three enums named in release-guard.cs are declared in release-pipeline.publish.cs, as the comment now says. The delta changes no runtime behaviour, weakens no check and adds no suppression. The recorded validation covers it, so I ran no targeted command. The goal restatement matches the task. No new findings.
