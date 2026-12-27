## Goal (implementer restatement)

Fix four small runtime faults.
- **RR-core-03:** Constructed: the exclusive gate belongs to an app, but the record of who holds it does not.
- **RR-core-05:** Constructed: an ordinary enum accepts a comma-separated list and binds a different member.
- **RR-core-06:** Constructed: SafeExceptionConverter does not cover the exception types that need it.
- **RR-core-09:** Evidence gap: the "commands invoked" counter leaves out failed commands.
- Remember which app's exclusive gate a call holds, not only that it holds one.
- Reject a comma list for an enum without `[Flags]`.
- Let `SafeExceptionConverter` accept derived exception types.
- Count a command before it runs, so that "commands invoked" includes failures. No source says which was meant. Record the choice in the Design region.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Implementer, task 693, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:33:14Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9b66dd32-7b1b-4085-aa01-28d201083b9d, max-turns 120, artifacts verdict.json — 2026-12-27T10:35:44Z

## Review

- Round 1: Done

## Notes

- Checked all four findings against this checkout. Generated route, option and JSON binding use EnumTypeConverter<TEnum>. The snapshot's default-type-converters.cs is absent.
- RunAsync is the shared entry point for explicit and implicit nested contexts. It combines the caller's immutable gate set with any host-held gates and restores the original set on exit, including exceptions. The try/finally also removes the need for the RCS1174 suppression.
- The first build flagged using placement, collection initialization and string comparison. Moved the import to global-usings.cs, used a collection expression and requested ordinal comparison.
- Initial test compilation flagged comment placement, braces and identifier names. The existing routing-35-call-context.cs also had unrelated TWA0023 and RCS1021 errors. Left that file unchanged and isolated the regression in routing-35b. The serialization test passed on the first run. Reran the other three together after corrections.

## Results

Nested calls now track each app's exclusive gate and can reenter a gate they already hold. Plain enums reject comma-separated names even when their combined value matches a member. Derived exceptions use the safe JSON format. Telemetry counts each command before dispatch so failures contribute to the invocation total.

### How to validate

- `./bin/dev build` passed with zero warnings and errors.
- Smoke with `./bin/dev test` followed by the four paths below in one command.
- `tests/timewarp-nuru-tests/routing/routing-29-enum-undefined-values.cs` passed 16/16. Expect Normal,High to fail for Priority and named flag combinations to succeed.
- `tests/timewarp-nuru-tests/routing/routing-35b-exclusive-gates.cs` passed 1/1. Expect a second app to take its own gate, reentry into the first to succeed, and the child to forget inherited gates on exit.
- `tests/timewarp-nuru-tests/serialization/serialization-01-safe-exception.cs` passed 1/1. Expect type, message and inner exception without targetSite.
- `tests/timewarp-nuru-tests/telemetry/telemetry-02-error-message-redaction.cs` passed 1/1. Expect one invocation for the throwing command and no secret in the span.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings were task-live-dead-end (one store read failed) and written-paths (103 unmatched paths). The audit removed the obsolete RCS1174 baseline entry.

### Review disposition

- Rounds: 1. Effort 2, roster `general`. Reviewed commit 95a043115846d6b8af7eb40e19400d0d19fd00cd.
- Findings: 0 bug, 0 suggestion, 0 nit. Open 0, fixed 0, wontfix 0.
- Disposition: clean.
- The reviewer read the diff and this record and ran no build, tests or audit. The existing `routing-35-call-context.cs` has no recorded run for this change; the CI multi-mode assembly includes it.
- Paths: `review/review-framework.md`, `review/round-1/`.
