# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9b103f7ce4dd4f974b37422e724b6b6cc3628b0c..331a55ba7e45a0797e36925c7177de702a9487ed
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.cs:8

Opportunity. Four Design comments described the code this change removed: endpoint filtering during emission, a separate endpoint list as the reason for the NURU_H007 dedupe, routes plus filtered endpoints in the route lookup, and generated ActivitySource and Meter fields. Trigger (produced): reading these files at the round 1 commit. Impact: Design regions are intent evidence, so they pointed the next change at code that no longer exists. Fix: correct the four sentences. Fixed in 5751b56b3: endpoint-extractor.cs, nuru-generator.diagnostics.cs, interceptor-emitter.method-body.cs and nuru-app-builder.configuration.cs now match the model builder, the category dedupe, the route list and the telemetry emitter. Recurrence: none practical, this is comment text.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:243

Violation, constructed. Filtering by a root route group no longer strips its prefix when that group inherits from a base class with no prefix. Trigger (constructed): abstract class EndpointBase; [NuruRouteGroup("admin")] AdminGroup : EndpointBase; DiscoverEndpoints(typeof(AdminGroup)). The match is at index 1 and Skip(Math.Max(1, i)) keeps "admin", so the command is 'admin deploy' where it was 'deploy' before this change. Found by reading the code, not by running it. Impact: a plain base class changes the command words, although the Design region says a root group's prefix is stripped. Fix: treat the first hierarchy entry with a non-empty prefix as the root and skip past it when the match is at or before it, except that a match on an unprefixed base above it needs a decision. Recurrence: a generator-19 case with an unprefixed base above the root group. Wontfix: constructed trigger, recorded once. Round 1 searched the org's master worktrees and found no filtered root group with a base class.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.cs:243

Opportunity. Inline copies of the global:: strip remain beside CSharpIdentifierUtils.WithoutGlobalPrefix: service-extractor.cs:243 and :249, framework-services.cs:26, :37, :54 and :81, service-definition.cs:26 and :66, parameter-binding.cs:140, enum-info-extractor.cs:83 and :103 (lines as of round 1). Trigger (produced): present in the code. Impact: duplication only; behavior is the same. Fix: call the shared helper, and keep one of the two registered-service checks. Recurrence: none needed beyond the shared helper. Wontfix: the accepted RR-emit-11 correction names five identical copies, all five are merged, and the card says to change only what it names.

## Reviewer summary

Round 2 review of task 696 at 331a55ba7. No finding is open.

The fix pass changed only four Design comments. No generator, runtime or test code changed since round 1. I read each new comment against the code it describes, and all four are accurate, so M1 is fixed.

M2 and M3 stay wontfix:
- M2: a filtered root group that inherits from a base class with no prefix keeps its own prefix. No filtered root group in the org's master worktrees has a base class.
- M3: inline `global::` strips remain outside the five copies the card's finding covers.

I ran no build, tests or audit. The recorded fix-pass results are a passing build, 8 of 8 tests in generator-19, and an audit with zero failures. The record does not claim a full test run, so CI still has to cover the rest of the suite. The branch was 19 commits behind master in the local, unfetched context.

I added the review disposition (accepted-exceptions) to the Results section of work.md and left it unstaged for the host. The restated goal matches the task, so I recorded no misread.
