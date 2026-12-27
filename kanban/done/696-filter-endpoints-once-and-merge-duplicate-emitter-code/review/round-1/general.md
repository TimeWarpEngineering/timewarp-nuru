# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3adfb1a32f01e58fb026da1f78ba3afdcd5ea35e..9b103f7ce4dd4f974b37422e724b6b6cc3628b0c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.cs:8

Opportunity. Four Design comments still describe the code this change removed. Trigger (produced): reading these files at this commit. (1) endpoint-extractor.cs:8 says endpoints are filtered per app via FilterEndpointsForApp() 'during emission'; filtering now happens once, when the model is built. (2) nuru-generator.diagnostics.cs:15-16 says NURU_H007 dedupes because a route can appear 'both in an app's routes and in the endpoint list'; there is no endpoint list any more, and the reason is now that several apps can select the same endpoint. (3) interceptor-emitter.method-body.cs:12 says 'Only this app's routes (plus filtered endpoints)'; the app's routes already include them. (4) source/timewarp-nuru/builders/nuru-app-builder/nuru-app-builder.configuration.cs:18 says UseTelemetry() makes the generator emit ActivitySource/Meter; those fields were deleted. Impact: Design regions are intent evidence, so these lines point the next change at a second filter and at fields that do not exist. Fix: correct the four sentences; no code change. Recurrence: none practical, this is comment text.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:243

Violation, constructed. Filtering by a root route group no longer strips its prefix when that group inherits from a base class with no prefix. Trigger (constructed): abstract class EndpointBase; [NuruRouteGroup("admin")] AdminGroup : EndpointBase; DiscoverEndpoints(typeof(AdminGroup)). The hierarchy is [EndpointBase:"", AdminGroup:"admin"], the match is at index 1, and Skip(Math.Max(1, i)) keeps "admin", so the command is 'admin deploy'. Before this change it was 'deploy', and it is still 'deploy' when AdminGroup has no base class. Found by reading the code, not by running it. Impact: a plain base class changes the command words, although the Design region says a root group's prefix is stripped. The new test covers only an unprefixed class in the middle of the chain. Fix: treat the first hierarchy entry with a non-empty prefix as the root, and skip past it when the match is at or before it, except that a match on an unprefixed base above it needs a decision. Recurrence: a generator-19 case with an unprefixed base above the root group. Wontfix: constructed trigger, recorded once. I searched the NuruRouteGroup classes and DiscoverEndpoints(typeof(...)) calls in the org's master worktrees, and every filtered root group there has no base class.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.cs:243

Opportunity. Inline copies of the global:: strip remain beside the new CSharpIdentifierUtils.WithoutGlobalPrefix: service-extractor.cs:243 and :249 (IsServiceTypeRegistered, which repeats ExtensionMethodLowerer.AlreadyRegistered), framework-services.cs:26, :37, :54 and :81, service-definition.cs:26 and :66, parameter-binding.cs:140, enum-info-extractor.cs:83 and :103. Trigger (produced): present at this commit. Impact: duplication only; behavior is the same. Fix: call the shared helper, and keep one of the two registered-service checks. Recurrence: none needed beyond the shared helper. Wontfix: the accepted RR-emit-11 correction names five identical copies, all five are merged, and the card says to change only what it names.

## Reviewer notes

Reviewed the full source and test diff from 3adfb1a32 to 9b103f7ce against the task, the implementer's restated goal, and the RR-emit-10 and RR-emit-11 evidence in task 643.

Endpoint filtering: the model builder filters once and stores fluent routes followed by selected endpoints, in the same order the emitter used. All readers of RoutesEquatableArray and AllRoutes were checked. AllRoutes can now repeat an endpoint that several apps select, and its three consumers (handler factories, enum candidates, NURU_H007) all remove duplicates. Keeping a prefix per group type fixes multi-word groups and unprefixed classes in the middle of a chain. An unprefixed base above the root group now behaves differently from before (M2, constructed).

Emitter cleanup: GetBuiltInConversion, runtimeDIServices and TopologicalSort have no remaining references in source or tests. Dropping the sort is safe because services are built on first read, so only declaration order changes. The shared help tables keep the previous text, styling and blank lines for root and per-command help. The telemetry setup still subscribes to TimeWarp.Nuru, which the workflow spans use. The five named global:: helpers are merged; other inline copies remain (M3).

Tests: the generator-43 expectation changes match the stated telemetry change and still pin the same subscriptions. The generator-51 edit is only a lambda parameter rename. Neither weakens a check.

Record: the Results section lists a passing build, seven targeted test files and an audit pass, and does not claim a full suite run. The restated goal matches the task.

Conclusion: no blocking code defect. Four Design comments need correcting (M1).
