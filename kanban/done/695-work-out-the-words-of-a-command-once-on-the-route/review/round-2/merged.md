# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 65f06b4d9b181699d3ff74b6e56b43121c36cac1..0c98509cf4723a7eeaa29407715c98078bdc7225
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. The Design region states that null and empty lists both name the default route. The test fixtures now set `LiteralWords`, and both the null and the empty case are asserted.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, what it excludes, the empty array and the null from older CLIs, and the false sentence is replaced. The Design region in capabilities-response.cs gives the null and empty meanings. The text matches `RouteForm.LiteralWords` and the capabilities emitter.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed: the fix pass 2 gates record passing runs of routing-28, 33b, 34, 37 and 41, capabilities-01, 02, 04 and 08, generator-30 and mcphost-01b, 108 tests in total. `Should_rank_a_short_alias_by_its_own_specificity` in generator-30-nuru-r003-overlap.cs pins that alias `rl` is reported as unreachable behind `rl {filter?}`.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: ir-group-builder names `RouteForm`, the help emitter's Design region covers alias spellings, and the alias bullet is removed from the matcher partial. That file is renamed to route-matcher-emitter.forwarding-and-positionals.cs. No source file still refers to the deleted members.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; no route found in this repo has that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer summary

Round 2 reviewed the changes since round 1 (65f06b4d9 to 0c98509cf): the fix pass and the merge of origin/master. M1 to M4 are fixed, there are no new findings, and nothing is open. M5 stays wontfix because no route in this repo has the shape that triggers it, so the disposition is accepted-exceptions.

What changed since round 1:
- **M1:** the second pattern parser in the MCP host is gone. Tool names come only from the catalog's `LiteralWords`, and null or empty lists both give the default name.
- **M2:** `literalWords` is documented on the agent invocation page and in the Design region of the capabilities response.
- **M3:** all the missing test files were run and recorded, 108 tests in total. A new overlap test pins that an alias is ranked by its own score.
- **M4:** the stale Design regions are corrected and the matcher file is renamed for what it now holds.

The merge conflict was resolved correctly: route filtering runs before a tool name is reserved, and both sides' test assertions are kept. The restated goal still matches the task, so there is no misread to record.

I read the diff and the recorded results. I ran no build, tests, audit or targeted command. After the merge, the record shows a build, an audit and one test file (12 passed), so CI is the first full run of the merged tree. The branch is three commits behind master, and a trial merge was clean. No pull request exists yet, so there is no CI result.

One follow-up outside this repo: ganda's `capabilities-merge.cs` rebuilds each endpoint member by member. When ganda takes this Nuru version, `Prefix` needs to copy `LiteralWords` with the group word in front, or merged catalogs will omit it. I found no code that names MCP tools from those merged catalogs, so nothing breaks today.

I added the round 2 disposition to `## Results` in `work.md` and left it unstaged.
