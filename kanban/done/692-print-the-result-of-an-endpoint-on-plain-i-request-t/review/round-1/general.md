# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7b34f7d987bf7a394f33a42977e5a30751d3d54f..0fdd6b35da7f68ef30d3181722b15a17a125d6ef
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/telemetry-options-extractor.cs:47

Violation, constructed. Telemetry options set with a compound assignment are now skipped silently. Trigger (constructed): UseTelemetry(o => o.ServiceName ??= "x") or o.EnableTracing &= false. The old extractor accepted any AssignmentExpressionSyntax, so it applied a constant value and reported NURU_T001 for a non-constant one. BuilderOptionReader.ReadLambda accepts only SimpleAssignmentExpression, and telemetry passes no unsupported callback, so the option is dropped with no diagnostic. Impact: the file's Design rule that a non-constant assignment to a known option is never skipped in silence no longer holds for this shape. Fix: pass an unsupported callback from TelemetryOptionsExtractor that reports when the skipped node assigns a known option. Recurrence: a compound-assignment case in generator-43-telemetry-options.cs. Wontfix rationale: constructed trigger. A text search of the org repos' master checkouts found no compound assignment to these options. Recorded once; does not block.

## Reviewer notes

I read the full source and test diff, the surrounding extractors and emitters, the RR-extract-12 evidence in task 643, and the recorded Results.

Response type: DescribeResponse now supplies the handler return type for both endpoint paths from IRequest<T>. The timewarp-mediator interface declarations confirm that the generic command and query interfaces derive from it and that the non-generic ones do not, so void commands keep a plain Task return. InferMessageType is unchanged, so an [Operation] on plain IRequest<T> stays undiscovered.

Bindable types: I compared the TypeConversionMap table with each removed list. The names match. The differences are additions: BigInteger and more short names in the handler checks, and sbyte and the unsigned keywords in NormalizeTypeName. Nullable reference types still match because FullyQualifiedFormat omits the annotation.

Literals: service constructor defaults now use the endpoint formatter. Enum defaults keep the member form, and a null default on a non-nullable value type now gives `default` instead of `null`.

Options reader: the help, REPL and telemetry readers behave as before for simple assignments and Add calls. The one regression is M1, on a constructed trigger.

Tests: the new tests cover the printed plain-request result and the [Operation] exclusion. The recorded gates cover the changed areas in 7 test files; the full suite is left to CI. The goal restatement matches the task.
