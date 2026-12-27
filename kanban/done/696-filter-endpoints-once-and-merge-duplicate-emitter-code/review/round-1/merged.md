# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3adfb1a32f01e58fb026da1f78ba3afdcd5ea35e..9b103f7ce4dd4f974b37422e724b6b6cc3628b0c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.cs:8

Opportunity. Four Design comments still describe the code this change removed. Trigger (produced): reading these files at this commit. (1) endpoint-extractor.cs:8 says endpoints are filtered per app via FilterEndpointsForApp() 'during emission'; filtering now happens once, when the model is built. (2) nuru-generator.diagnostics.cs:15-16 says NURU_H007 dedupes because a route can appear 'both in an app's routes and in the endpoint list'; there is no endpoint list any more, and the reason is now that several apps can select the same endpoint. (3) interceptor-emitter.method-body.cs:12 says 'Only this app's routes (plus filtered endpoints)'; the app's routes already include them. (4) source/timewarp-nuru/builders/nuru-app-builder/nuru-app-builder.configuration.cs:18 says UseTelemetry() makes the generator emit ActivitySource/Meter; those fields were deleted. Impact: Design regions are intent evidence, so these lines point the next change at a second filter and at fields that do not exist. Fix: correct the four sentences; no code change. Recurrence: none practical, this is comment text.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:243

Violation, constructed. Filtering by a root route group no longer strips its prefix when that group inherits from a base class with no prefix. Trigger (constructed): abstract class EndpointBase; [NuruRouteGroup("admin")] AdminGroup : EndpointBase; DiscoverEndpoints(typeof(AdminGroup)). The hierarchy is [EndpointBase:"", AdminGroup:"admin"], the match is at index 1, and Skip(Math.Max(1, i)) keeps "admin", so the command is 'admin deploy'. Before this change it was 'deploy', and it is still 'deploy' when AdminGroup has no base class. Found by reading the code, not by running it. Impact: a plain base class changes the command words, although the Design region says a root group's prefix is stripped. The new test covers only an unprefixed class in the middle of the chain. Fix: treat the first hierarchy entry with a non-empty prefix as the root, and skip past it when the match is at or before it, except that a match on an unprefixed base above it needs a decision. Recurrence: a generator-19 case with an unprefixed base above the root group. Wontfix: constructed trigger, recorded once. I searched the NuruRouteGroup classes and DiscoverEndpoints(typeof(...)) calls in the org's master worktrees, and every filtered root group there has no base class.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.cs:243

Opportunity. Inline copies of the global:: strip remain beside the new CSharpIdentifierUtils.WithoutGlobalPrefix: service-extractor.cs:243 and :249 (IsServiceTypeRegistered, which repeats ExtensionMethodLowerer.AlreadyRegistered), framework-services.cs:26, :37, :54 and :81, service-definition.cs:26 and :66, parameter-binding.cs:140, enum-info-extractor.cs:83 and :103. Trigger (produced): present at this commit. Impact: duplication only; behavior is the same. Fix: call the shared helper, and keep one of the two registered-service checks. Recurrence: none needed beyond the shared helper. Wontfix: the accepted RR-emit-11 correction names five identical copies, all five are merged, and the card says to change only what it names.

## Reviewer summary

Round 1 review of task 696 at 9b103f7ce. The refactor is sound. Each app now stores its fluent routes followed by its filtered endpoints. Dispatch, help, capabilities, completion, REPL and JSON binding all read that one list, and the second copy of the filter in the emitter is gone.

One finding is open (M1). Four Design comments still describe the code this change removed: filtering during emission, a separate endpoint list, and generated ActivitySource and Meter fields. The fix is comment text only.

Two nits are recorded as wontfix:
- M2: a root group that inherits from a base class with no route prefix used to lose its own prefix when filtered, and now keeps it. No group in the org's master worktrees has that shape, so it does not block. The fix is about one line plus a test and could go in with the M1 pass.
- M3: several inline copies of the `global::` strip remain. They are outside the five copies the accepted finding named, and all five are merged.

The implementer's restated goal matches the task, so I recorded no misread. I ran no build, tests or audit. I relied on the recorded results: build passed, seven targeted test files passed, audit passed with two warnings. The record does not claim a full test run, so CI still has to cover the rest of the suite.

Two side effects are worth knowing. NURU_H007 warnings and the explicit handler factories now cover only endpoints that some app selects. Endpoints whose prefix comes from NuruCliBinding now keep it under a type filter, which the Design comment states.

## Reviewer detail

fix pass needed for open findings M1
