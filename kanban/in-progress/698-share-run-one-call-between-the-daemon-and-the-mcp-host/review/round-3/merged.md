# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 58766823a2fc0b09b0630540958496ca08b0bb5a..564aa45d602d0989257b88fb55f8a6fb4d974ea0
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:60

Violation, fixed. The OutOfMemoryException filters let a handler's allocation failure escape the runner. The filters are gone, and any faulted call now goes through FailureAsync, which returns exit 1 with the message. A renderer that runs out of memory falls back to the original message. mcphost-05-problem-errors.cs covers the local MCP path and the daemon path, and it was rerun after the last edit.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:225

Opportunity, documentation drift, fixed in round 2. The rendered-text rule is stated for local and forwarded calls, and the changelog has an entry citing 698. The round 3 delta does not touch either file, and the mapping code they describe is unchanged.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity, fixed in round 2. Purpose names both ConsoleRedirect and NuruConsoleRouter, and Design says why each host redirects its session output. The round 3 delta does not touch this file.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture: the renderer writes primitives with a culture-sensitive ToString(), and ParseRenderedScalar reads decimals with NumberStyles.Number and the invariant culture, so '1,5' parses as 15. No org machine or command is known to run a host under such a culture. Fix if it is ever needed: render numeric primitives with the invariant culture and drop AllowThousands from the decimal parse. Rationale for wontfix: constructed trigger, recorded once; it does not block.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:58

Violation, fixed. RenderProblemOr had a rethrow behind a condition that was never true, whose only effect was to keep CA1031 quiet. That guard, its Design sentence and both general catches are gone. RunCallAsync awaits the call with Task.WhenAny, reads a fault from the task and catches only OperationCanceledException. This is the pattern the CLI boundary already uses, with its reason recorded in the Design region of nuru-app.cli-run.cs. RenderProblemOrAsync awaits the render task with SuppressThrowing and returns the original message unless the render completed. Every branch can be reached, and the Design region describes the fallback. The CA1031 suppressions proposed in round 2 were not added, and none are needed because no catch-all remains.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/698-share-run-one-call-between-the-daemon-and-the-mcp-host/work.md:92

Opportunity, fixed. 'Round 2 fix validation' records the four requested files as run after the M5 edit: mcphost-03-concurrency.cs passed 6, mcphost-05-problem-errors.cs passed 6, daemon-01-server.cs passed 12 and daemon-04-concurrency.cs passed 6. The build and the audit are recorded as passing too. These cover daemon exit 130, propagated MCP cancellation and the renderer fallback.

## Reviewer summary

Round 3 reviewed the fix delta 58766823a..564aa45d6 for task 698 on the general axis. The result is Done: no findings are open. M1, M2, M3, M5 and M6 are fixed, M4 stays wontfix, and there are no new findings.

What the last fix pass changed:
- M5: the guard that could never be true is gone, and so are both general catch blocks. The call runner now reads a handler failure from the finished task, which is the pattern the CLI boundary already uses and explains in nuru-app.cli-run.cs. A failing problem renderer still falls back to the original error message.
- M6: the cancellation, concurrency and problem-error test files were rerun after the edit and recorded in work.md, all passing.

The implementer did not restore the CA1031 suppressions that round 2 proposed. I accept that, because no catch-all remains for the rule to flag.

One small behaviour change comes with the fix: the problem renderer now runs inside the call's context. Anything it writes to the console goes to that call's output, and relative paths resolve against the call's directory. I checked the generated service-scope code by reading it, and the renderer does not pick up a disposed scope this way.

I ran no build, tests, audit or targeted command; this rests on the diff, the code and the recorded results. The implementer restatement matches the task, so there is no misread to record. I added a "Review disposition" section to Results in work.md and left it unstaged.

Follow-ups:
- The branch was 21 commits behind master at review time, so CI on the pull request is the check against current master.
- The Daemon and McpHost packages now use internal core types, so the three packages must be upgraded together.
