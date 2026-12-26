# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ec5960a264f313117d6e3156d463f97897a1d4eb..3565d6de09ba1d8f7101348e325a7b2c75ed82a1
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/release-pipeline.gates.cs:176

Violation. The shipped DevCli content no longer compiles in the repo's own consumer check. Trigger (produced): `dotnet build` in tests/devcli-consumer-check, which .github/workflows/workflow.yml runs in the samples stage. I ran that one targeted command to check this suspected bug. It failed with `release-pipeline.gates.cs(176,58): error CS0103: The name 'JsonSerializer' does not exist in the current context`. The old code lived in tools/dev-cli, which has a global using for System.Text.Json. DevCli content cannot assume that using, and release-command.guards.cs writes the full name for this reason. Impact: the CI samples stage fails, and a consumer without that global using cannot build. Fix: write `System.Text.Json.JsonSerializer.Deserialize(...)`. Do not add the using to the consumer check, because that would weaken the check. Recurrence: the consumer check already catches this; run it before finishing and record the result in work.md, whose validation list does not mention it.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/release-pipeline.cs:7

Violation. `ReleasePipeline` is an internal, non-static class in content/any/services, so every consumer compiles it, but nothing in the shipped content constructs it. ReleaseCommand calls only its static members, and the only constructor call is in this repo's own workflow-command.cs. Trigger (produced): CA1812 is on in tests/devcli-consumer-check and is deliberately not suppressed in timewarp-amuru's tools/dev-cli/Directory.Build.props. Impact: once M1 is fixed, the consumer check should fail on CA1812, and so should a warnings-as-errors consumer that upgrades before adopting the pipeline. This is from reading, not from a run. The same rule is recorded in build/TimeWarp.Nuru.DevCli.props (kanban 578) and in the Design region of dev-audit-tree-stamp.cs. Fix: move `ListRunsAsync` and `Candidates` into a static class that stays in services/. Ship the ReleasePipeline files as opt-in content, for example content/any/release/, and compile them explicitly in tools/dev-cli and in the devcli tests. Document the Compile line for consumers. Do not suppress CA1812. Recurrence: the consumer check, rerun after M1 is fixed.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:21

Violation. Required coverage is missing. The task asks for one tested service where a repository supplies only what differs, such as the feed and the site to notify. Those are the two new constructor parameters, and no test exercises either one. The two tests cover a wrong tag stopping at stage 1 and the ordering of candidate runs. Trigger (produced): any later edit that ignores `feed`, calls `notifyAsync` before the pushes finish, or calls it after a failed push would pass every test. Impact: the other repositories will delete their own copies and rely on this behaviour. Fix: test the push step against a temporary folder used as the feed, since `dotnet nuget push` accepts a local folder. Assert that the package lands in that folder, that notify runs once with the projects and version after all pushes, and that it does not run when a push fails. Make the push-and-notify step internal so a test can call it without the Git and GitHub gates. Recurrence: these tests.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/647-move-the-release-pipeline-into-time-warp-nuru-dev-cli/task.md:16

Violation. The checklist ticks `prove it with dev release --dry-run`, but the record in work.md does not show that proof. The recorded run refused the dirty tree and then exited 1 at the master-only guard. The Results say it does not exercise a successful master preview or live run selection. Impact: the switch to the typed `ListRunsAsync` in `dev release` has never run against GitHub, and that is the part of `dev release` this change touched. Fix: build this branch's ./bin/dev and run its `release --dry-run` with the clean, synced origin-home master worktree as the working directory. The dry run creates no tag and no release. Record the output through the CI run guard in work.md. If a guard before the run lookup refuses there, untick the item and record which guard stopped it.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/release-pipeline.gates.cs:1

Opportunity. The move deleted the Design regions of workflow-command.release.cs, .attestation.cs and .publish.cs, and the three new files carry only a Purpose region. Trigger (produced): the next reader of the shared pipeline. Lost reasoning includes why empty stderr from `git rev-parse -q --verify` means no tag, why a git error must never be reported as not an ancestor, why GhUnavailable and GhFailed stay separate, why the artifacts folder is cleared before a download, and why an unset attestation mode means require. Impact: nine repositories will share this code without the constraints that explain it. Several comments also still point at the old location: the `Partial files: .verification, .release, .attestation, .publish` line in tools/dev-cli/endpoints/workflow-command.cs, the Purpose and attestation text in workflow-command.verification.cs, ci-run-promotion.cs:6, publish-state.cs:16 and release-command.cs:59. Fix: carry the Design text into the new files, add the feed and notify contract (notify runs after all pushes, and an exception from it fails the push stage), and correct the stale references.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity. Documentation drift and one leftover. The services table in source/timewarp-nuru-devcli/readme.md has no row for `ReleasePipeline` or `WorkflowStageSpan`. The next-release section of migration-notes.md still tells repositories with their own pipeline to add the Debug-assembly check by hand, and does not say a shared pipeline now does it. Trigger (produced): timewarp-amuru task 204 is already filed to delete its copy and call the shared one. Impact: that work has no written steps for constructing the service, setting the feed or passing the notification. Fix: add the readme rows and a migration entry with a short construction example, matching the opt-in layout chosen for M2. Also, no production code deserializes `List<CiRunSummary>` any more. Remove its JsonSerializable line from dev-cli-json-context.cs and change the run-list cases in promotion-04-json-parse.cs to cover the path now in use, or delete them.

## Reviewer summary

I reviewed 3565d6de0 against ec5960a26. The move into DevCli is faithful: I compared the old and new release code gate by gate, and the order, refusal messages, attestation policy, artifact download and push behaviour are unchanged. Run lookup now uses Amuru's `ListRunsAsync` in both `dev release` and the CI promotion, as the task asked. The goal restatement matches the task, so there is no misread.

It is not ready to merge, because the DevCli package content no longer compiles as a consumer compiles it. I ran one targeted command, `dotnet build` in `tests/devcli-consumer-check`, and it failed with CS0103 on `JsonSerializer` in `release-pipeline.gates.cs`. CI runs the same build in the samples stage, so CI will be red (M1). By reading, the same project should then hit CA1812, because nothing in the shipped content constructs `ReleasePipeline` (M2). I did not run that one.

Two more findings are bugs. The feed and notify options, which are the only parts a repository supplies, have no test (M3). The checklist ticks the `dev release --dry-run` proof, but the recorded run stopped at the master-only guard, so the new typed run lookup has never run against GitHub (M4). The two suggestions cover the lost Design rationale with stale references (M5), and missing readme and migration notes with a leftover JSON type (M6).

I did not run the full build, the test suite or the audit; those rest on the implementer's record, which does not mention the consumer check. I added a round 1 note to `work.md` and left it unstaged. There is no disposition yet, because findings are open.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
