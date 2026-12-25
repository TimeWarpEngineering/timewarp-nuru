# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e2706345f73aa6e7e59deff81f29c343e05ca125..ca52957abe1ffec8a7c652730bc3f9d48c2c2d9c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:51

Opportunity. The changelog does not mention the new behavior. Trigger (produced): any UseTelemetry app started by a process that exports TRACEPARENT, such as a ganda walk, now joins that trace instead of starting its own. Impact: the Unreleased section still says only that the command span is a child of Activity.Current, so a reader upgrading to 4.0.0-beta.31 does not learn about the changed parentage. Fix: add a Telemetry line under Unreleased / Added saying that with no current activity the command span joins the caller's trace from TRACEPARENT and optional TRACESTATE, and that a missing or malformed value starts a new trace (644). Recurrence: none proposed; this is a judgment call per change.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs:104

Opportunity. No test sets TRACEPARENT while an ambient activity exists. Trigger (produced): a host activity, or a command run inside another command span, in a process that has TRACEPARENT set, as under a ganda walk. The code is correct by reading: GetRemoteParent returns default when Activity.Current is set. Impact: if that guard were removed, the explicit remote context would win and the span would skip its local parent, yet the suite would still pass wherever TRACEPARENT is unset. The documentation and the How to validate record both state this precedence. Fix: in Should_parent_command_span_under_ambient_activity, or a sibling test, set a valid TRACEPARENT with a different trace ID, assert the span keeps the host activity's TraceId and SpanId as parent, and restore the variable in a finally block. Recurrence: that test.

## Reviewer summary

Round 1 review of task 644 at ca52957ab. The change does what the task asks: when there is no current activity, TelemetryBehavior parses TRACEPARENT (and optional TRACESTATE) and passes the remote context to StartActivity, with no private field write. Missing, malformed and zero-ID parents fall back to a new trace. The three requested tests exist, the telemetry page describes the behavior, and my own search of the local master checkouts found the same 12 copies that work.md lists. The implementer restatement matches the task, so there is no misread to record. I found no bugs. Two suggestions are open: changelog.md has no entry for this user-visible change, and no test sets TRACEPARENT while an ambient activity exists, so the documented precedence is unprotected. I reviewed by reading the diff and the recorded results; I ran no build, test or audit. I added a short round 1 note under Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
