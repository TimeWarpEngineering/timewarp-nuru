# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 58766823a2fc0b09b0630540958496ca08b0bb5a..564aa45d602d0989257b88fb55f8a6fb4d974ea0
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:60

Violation, fixed. The OutOfMemoryException filters let a handler's allocation failure escape the runner. The filters are gone, and any faulted call now goes through FailureAsync, which returns exit 1 with the message. A renderer that runs out of memory falls back to the original message. mcphost-05-problem-errors.cs covers the local MCP path and the daemon path, and it was rerun after the last edit.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/mcp-hosting.md:225

Opportunity, documentation drift, fixed in round 2. The rendered-text rule is stated for local and forwarded calls, and the changelog has an entry citing 698. The round 3 delta does not touch either file, and the mapping code they describe is unchanged.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity, fixed in round 2. Purpose names both ConsoleRedirect and NuruConsoleRouter, and Design says why each host redirects its session output. The round 3 delta does not touch this file.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture: the renderer writes primitives with a culture-sensitive ToString(), and ParseRenderedScalar reads decimals with NumberStyles.Number and the invariant culture, so '1,5' parses as 15. No org machine or command is known to run a host under such a culture. Fix if it is ever needed: render numeric primitives with the invariant culture and drop AllowThousands from the decimal parse. Rationale for wontfix: constructed trigger, recorded once; it does not block.

### M5 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:58

Violation, fixed. RenderProblemOr had a rethrow behind a condition that was never true, whose only effect was to keep CA1031 quiet. That guard, its Design sentence and both general catches are gone. RunCallAsync awaits the call with Task.WhenAny, reads a fault from the task and catches only OperationCanceledException. This is the pattern the CLI boundary already uses, with its reason recorded in the Design region of nuru-app.cli-run.cs. RenderProblemOrAsync awaits the render task with SuppressThrowing and returns the original message unless the render completed. Every branch can be reached, and the Design region describes the fallback. The CA1031 suppressions proposed in round 2 were not added, and none are needed because no catch-all remains.

### M6 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/698-share-run-one-call-between-the-daemon-and-the-mcp-host/work.md:92

Opportunity, fixed. 'Round 2 fix validation' records the four requested files as run after the M5 edit: mcphost-03-concurrency.cs passed 6, mcphost-05-problem-errors.cs passed 6, daemon-01-server.cs passed 12 and daemon-04-concurrency.cs passed 6. The build and the audit are recorded as passing too. These cover daemon exit 130, propagated MCP cancellation and the renderer fallback.

## Reviewer notes

Reviewed the fix delta 58766823a..564aa45d6, whose only product file is nuru-call-runner.cs, plus the updated Results record. Traced success, handler fault, requested cancellation and unrequested cancellation through RunCallAsync for both hosts. Each gives the same result as the original host code: exit 1 with the message for a failure, exit 130 for a cancelled daemon call, and propagated cancellation for MCP. Compared the task-observing pattern with nuru-app.cli-run.cs and found it is the existing convention, so it is not a new way around CA1031. Checked the move of the problem renderer into the call context against NuruCallContext, NuruExclusiveLease and the generated service-scope code. The generated per-call scope is held separately from the call context, so the renderer does not see a disposed scope. M5 and M6 are resolved, M1 to M3 stay fixed, and M4 stays wontfix as a constructed trigger. No new findings. The goal restatement matches the task, so there is no misread. No build, test, audit or targeted command was run.
