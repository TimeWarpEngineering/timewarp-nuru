# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ca52957abe1ffec8a7c652730bc3f9d48c2c2d9c..739e573dc79449aea2647b6a8cab83dc3481c032
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity. The changelog did not mention that a UseTelemetry command span now joins the caller's trace from TRACEPARENT. Trigger (produced): an app started by a process that exports TRACEPARENT, such as a ganda walk. Impact: a reader upgrading would not learn about the changed parentage. Fix: add an Unreleased / Added entry. Fixed in cd5b18afa: the entry covers TRACEPARENT, optional TRACESTATE, the no-current-activity condition, and the new trace on a missing or malformed value (644).

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs:106

Opportunity. No test set TRACEPARENT while an ambient activity existed, so the documented precedence was unprotected. Trigger (produced): a host activity in a process that has TRACEPARENT set. Impact: removing the Activity.Current guard would have gone unnoticed. Fix: set a competing TRACEPARENT in the ambient activity test. Fixed in cd5b18afa: Should_parent_command_span_under_ambient_activity sets a valid TRACEPARENT with a different trace ID, asserts the host TraceId and SpanId, and restores the variable in a finally block.

## Reviewer notes

Reviewed the delta ca52957ab..739e573dc: the changelog entry, the strengthened ambient activity test, and the kitchen record. I also reread TelemetryBehavior to check both against the code. The changelog text matches the behavior. The test sets the competing remote parent after the host activity starts, keeps the original assertions, and restores the environment on failure, so no check was weakened. Without the Activity.Current guard, the explicit remote context would give the span a different trace ID and the test would fail. The recorded build, test and audit results name the fix pass and cover the change; I did not rerun them. Conclusion: M1 and M2 are fixed, with no new findings.
