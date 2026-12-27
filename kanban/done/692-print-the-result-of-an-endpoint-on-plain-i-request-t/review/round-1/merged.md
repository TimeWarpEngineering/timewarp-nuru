# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7b34f7d987bf7a394f33a42977e5a30751d3d54f..0fdd6b35da7f68ef30d3181722b15a17a125d6ef
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/telemetry-options-extractor.cs:47

Violation, constructed. Telemetry options set with a compound assignment are now skipped silently. Trigger (constructed): UseTelemetry(o => o.ServiceName ??= "x") or o.EnableTracing &= false. The old extractor accepted any AssignmentExpressionSyntax, so it applied a constant value and reported NURU_T001 for a non-constant one. BuilderOptionReader.ReadLambda accepts only SimpleAssignmentExpression, and telemetry passes no unsupported callback, so the option is dropped with no diagnostic. Impact: the file's Design rule that a non-constant assignment to a known option is never skipped in silence no longer holds for this shape. Fix: pass an unsupported callback from TelemetryOptionsExtractor that reports when the skipped node assigns a known option. Recurrence: a compound-assignment case in generator-43-telemetry-options.cs. Wontfix rationale: constructed trigger. A text search of the org repos' master checkouts found no compound assignment to these options. Recorded once; does not block.

## Reviewer summary

I reviewed commit 0fdd6b35d against task 692. Both checklist items are met, and no findings are open.

RR-x-03: a `[NuruRoute]` class on plain `IRequest<T>` now prints its result. Both extractors get the response type from `MediatorResponseType` through `DescribeResponse`. The timewarp-mediator source shows that `ICommand<T>`, `IQuery<T>` and `IIdempotentCommand<T>` all lead to `IRequest<T>`. The non-generic `IRequest` and `ICommand` do not, so commands with no result still print nothing. An `[Operation]` type with no mediator kind is still not an endpoint, and a test covers that.

RR-extract-12: literal formatting, bindable types, response type and options-lambda reading each have one owner now.

There is one constructed nit, recorded as wontfix (M1). Compound assignments such as `??=` in a `UseTelemetry` lambda used to be read and are now skipped with no diagnostic. I found none in the org master checkouts.

I ran no build, tests or audit. The recorded Results list a passing build, 59 passing tests in 7 files and a passing audit. The full test suite was not recorded, so that is left to CI. The implementer's goal restatement matches the task, so there is no misread to record. I added the review disposition to `work.md` and wrote `review/disposition.md`; both are unstaged for the host.
