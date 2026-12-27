# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: c776f85a911e1fbf1c564aed1c37db0f54c30b1d..1786bad3b38c41a3c5f954aca9dca1435508453e
- Round: 3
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

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. Null and empty lists both name the default route. Not touched by the round 3 delta.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, the empty array and the null from older CLIs, and the false sentence is replaced. Not touched by the round 3 delta.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed in fix pass 2, which records passing runs of the missing routing, capabilities, generator-30 and mcphost files. Fix pass 3 adds the build, generator-59 (9 passed) and audit results for its own change.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: the Design regions name `RouteForm` and cover alias spellings, and the matcher partial is renamed to route-matcher-emitter.forwarding-and-positionals.cs. Not touched by the round 3 delta.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; round 1 found no route in this repo with that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer summary

Round 3 reviewed the changes since round 2 (0c98509cf to 1786bad3b). The only non-kanban change is one test assertion, in dcef98a23. It is sound, there are no new findings, and nothing is open. M1 to M4 stay fixed and M5 stays wontfix, so the disposition is accepted-exceptions.

**Why CI was red:** run 52099231767 had one failing test, `Should_keep_a_mapped_referenced_endpoint_out_of_discovery` in generator-59. It expected the text `["ref-add"]` once in the generated code and found it twice. This task made the capabilities catalog emit `LiteralWords = ["ref-add"]`, which is the same text as the JSON route declaration.

**Why the fix does not weaken the check:** the test exists to prove that discovery does not register the mapped command in the second app. The new assertion counts only `__JsonRouteWords_… = ["ref-add"]` declarations and still requires exactly one. A leaked registration in either app would still be counted, and the neighbouring assertion that compares total declarations is unchanged. The commit records the reason.

**Gates:** the implementer recorded a clean build, 9 of 9 passing tests in generator-59, and an audit with zero failures. I ran no build, tests, audit or targeted command. I read the diff, the emitter and the CI log.

**Before merging:**
- **CI is not green yet.** PR #522 had no checks reported for its current head, dcef98a23, when I looked. The last completed run is the red one on the earlier commit.
- **Master has moved.** Task 701 has merged there since this branch last merged master. A trial merge has no text conflicts. The one source file both sides changed, `nuru-generator.model.cs`, is edited in separate places, and I found no use of the removed members I searched for. The merged result has not been compiled, so CI has to confirm it.

The restated goal still matches the task, so there is no misread to record. I added the round 3 disposition to `## Results` in `work.md` and left it unstaged.
