# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 65f06b4d9b181699d3ff74b6e56b43121c36cac1..0c98509cf4723a7eeaa29407715c98078bdc7225
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. The Design region states that null and empty lists both name the default route. The test fixtures now set `LiteralWords`, and both the null and the empty case are asserted.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, what it excludes, the empty array and the null from older CLIs, and the false sentence is replaced. The Design region in capabilities-response.cs gives the null and empty meanings. The text matches `RouteForm.LiteralWords` and the capabilities emitter.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed: the fix pass 2 gates record passing runs of routing-28, 33b, 34, 37 and 41, capabilities-01, 02, 04 and 08, generator-30 and mcphost-01b, 108 tests in total. `Should_rank_a_short_alias_by_its_own_specificity` in generator-30-nuru-r003-overlap.cs pins that alias `rl` is reported as unreachable behind `rl {filter?}`.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: ir-group-builder names `RouteForm`, the help emitter's Design region covers alias spellings, and the alias bullet is removed from the matcher partial. That file is renamed to route-matcher-emitter.forwarding-and-positionals.cs. No source file still refers to the deleted members.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; no route found in this repo has that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer notes

Reviewed the delta 65f06b4d9..0c98509cf: fix commit 01a8b552f, merge commit 0f55af356 and the updated Results record. Checked each round 1 finding against the current code.

M1 to M4 are fixed. Tool naming has one source of words, and no source file still refers to the deleted parser or matcher members. The documentation matches what `RouteForm` and the capabilities emitter produce. The test edits do not weaken any check: the capabilities-08 order assertion changed because a new member is now last, and it still checks the return type as well as the new member. The other test edits are identifier renames that keep their assertions.

The merge keeps the route filter from task 694 ahead of name reservation, and the conflicted test keeps both sides' assertions. No C# file in the TimeWarp repo checkouts on this machine, other than Nuru, uses `NuruMcpToolCatalog` or `GetToolName`, so a null word list affects no current caller there.

The restated goal matches the task. No new findings. M5 stays wontfix as a constructed trigger.
