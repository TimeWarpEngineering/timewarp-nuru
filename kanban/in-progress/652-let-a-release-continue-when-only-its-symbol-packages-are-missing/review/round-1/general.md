# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dc7370dc8ee8e638258b4bc578bbe133a22fbba4..dac974d90c4cf22604234296add4c4e0d1438575
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.publish.cs:66

Violation. The resumed release never pushes the missing symbol package. Trigger (produced): the .nupkg uploads, its .snupkg push fails, and the release is rerun at the tagged commit. The new Match path passes check-version, then PushAndNotifyAsync runs only `dotnet nuget push <id>.nupkg --skip-duplicate`. In the NuGet client, PackageUpdateResource.PushPackagePath pushes the companion .snupkg only when PushPackageCore returns true for the .nupkg, and with skipDuplicate a 409 Conflict makes it return false. The .snupkg is skipped, the exit code is 0, the pipeline prints SUCCEEDED and the notification runs. A partial publish has the same gap for any package whose .nupkg is already on the feed. Impact: RR-delivery-01 is not fixed, and what was a refusal is now a false success. The text at check-version-command.cs:261 and migration-notes.md:22-24 promises an upload that does not happen. Org repos that build .snupkg files include timewarp-terminal, timewarp-mediator, timewarp-state and timewarp-architecture. Fix: after each .nupkg push, push the matching `<id>.<version>.snupkg` explicitly with --skip-duplicate when that file exists in artifacts/packages, and fail the stage on a nonzero exit. An explicit .snupkg path goes through PushSymbolsPath, which does not depend on the .nupkg result; timewarp-terminal's workflow.release.cs already pushes the two files separately. To avoid sending symbols twice on a first release, push the .nupkg with the no-symbols option. Say in the migration note that the CI Packages-* artifact must contain the .snupkg files. Recurrence: a test in release-04-pipeline.cs with a local HTTP feed that answers 409 for the .nupkg and asserts that the .snupkg is still sent. Targeted command used to check this one suspected bug: `ilspycmd -t NuGet.Protocol.Core.Types.PackageUpdateResource` on NuGet.Protocol.dll from SDK 11.0.101.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs:84

Opportunity. The pipeline half of the decision has no test. Trigger (produced): any later edit to the tag gate or the handler construction. The new test sets PinnedReleaseVersion directly on CheckVersionCommand.Handler, so it proves the version comparison but not that TagPinStatus.Match sets the value or that NoTag leaves it null. Deleting `pinnedVersion = propsVersion`, or also setting it in the NoTag case, would leave every recorded test passing. Impact: the task asks to test that a run whose tag matches the commit continues and that an untagged run is still refused, and that rule lives in these lines. Fix: in release-04-pipeline.cs, which runs standalone, use a temporary git repository with a master branch, a fake feed that lists every package at the source version, and attestation off. With the version tag at HEAD, assert that the output reaches Step 3/6. Without the tag, assert that it stops at Step 2/6 with the already-released message. Recurrence: that test.

## Reviewer notes

Reviewed the full branch diff against the task and the implementer restatement, plus the code it reaches: the release pipeline's tag gate, version check and push step, the check-version handler, TelemetryBehavior, the dev CLI project setup, the migration note, and how other org repos build and push symbol packages. The version decision is correct by reading: only a Match tag pin sets the pinned version, a mismatch or git error still aborts earlier, and an untagged or standalone run still refuses. The push step defeats the purpose, because the NuGet client does not send a companion .snupkg after a skipped duplicate .nupkg (M1). The recorded tests cover the handler decision but not the pipeline wiring (M2). Deleting IncomingTraceContext is safe: no code references remain, TelemetryBehavior reads TRACEPARENT and TRACESTATE when there is no ambient activity, and the dev CLI references Nuru by project. The updated telemetry note matches that code. The recorded build, test and audit results cover the changed files and state that a live symbol upload was not verified. No check was silenced or weakened. The restatement matches the task.
