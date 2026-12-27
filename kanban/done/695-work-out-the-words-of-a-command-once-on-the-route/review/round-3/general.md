# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: c776f85a911e1fbf1c564aed1c37db0f54c30b1d..1786bad3b38c41a3c5f954aca9dca1435508453e
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. Null and empty lists both name the default route. Not touched by the round 3 delta.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, the empty array and the null from older CLIs, and the false sentence is replaced. Not touched by the round 3 delta.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed in fix pass 2, which records passing runs of the missing routing, capabilities, generator-30 and mcphost files. Fix pass 3 adds the build, generator-59 (9 passed) and audit results for its own change.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: the Design regions name `RouteForm` and cover alias spellings, and the matcher partial is renamed to route-matcher-emitter.forwarding-and-positionals.cs. Not touched by the round 3 delta.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; round 1 found no route in this repo with that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer notes

Reviewed the delta 0c98509cf..1786bad3b. Outside the kanban folder it is one assertion in generator-59-referenced-operation-endpoints.cs.

Checked whether the edit weakens the test. The CI log shows the old count was 2 where 1 was expected. The capabilities emitter now writes `LiteralWords = ["ref-add"]`, the same text the JSON route declaration uses. The JSON emitter writes `__JsonRouteWords{suffix}_{index} = [words];`, and the suffix is `_<appIndex>` when a compilation has more than one app, so the new filter matches declarations from both apps in this test. A leaked registration in the second app would still raise the count to 2 and would also break the unchanged comparison of total declarations. The commit and work.md state the reason, so this is not silent weakening.

The recorded fix pass 3 gates cover the change. Generator-59 was the only failing file in CI run 52099231767.

Also checked master, which gained task 701 after this branch's last merge. A trial merge has no text conflicts, the edits to nuru-generator.model.cs are in separate places, and a search for the main members each side removed found no broken use. The merged tree has not been compiled. PR #522 had no checks reported on its current head.

The restated goal matches the task. No new findings.
