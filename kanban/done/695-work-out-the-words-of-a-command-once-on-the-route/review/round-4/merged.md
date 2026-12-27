# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 9aff56c53538fbb8e3f1b75964bfb2772c363ad1..0a204ea8dfddc652d61b8ef02a51ac00a50e059f
- Round: 4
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

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. Null and empty lists both name the default route. The round 4 delta does not touch this file, and no reference to `LegacyWords` remains.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, the empty array and the null from older CLIs, and the false sentence is replaced. The merge in round 4 keeps this text.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed in fix pass 2, which records passing runs of the missing routing, capabilities, generator-30 and mcphost files. For the round 4 merge, the record adds a build, five test files (28 passed) and an audit with zero failures.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: ir-group-builder names `RouteForm`, the help emitter's Design region covers alias spellings, and the matcher partial is renamed to route-matcher-emitter.forwarding-and-positionals.cs. After the merge, no source file refers to the deleted members or to the removed `GroupHierarchyBuilder`. The changelog still names them as history, which is correct.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; no route found in this repo has that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer summary

Round 4 reviewed the changes since round 3 (1786bad3b to 0a204ea8d): fix pass 4 and the merge of origin/master at 9aff56c53. There are no new findings and nothing is open. M1 to M4 stay fixed. M5 stays wontfix, so the disposition is accepted-exceptions.

**The red CI run was not caused by this task.** I read the failed log of run 52101676710. All 12 failures are ExampleRetrieval tests in `test-multi`. Each one got HTTP 404 for the examples manifest that master had already removed. The merge brings in master's removal of that server, its test suite and its entry in the CI project. No reference to them remains in the source, test, tool or workflow files I searched.

**The merge was resolved correctly.** The one source conflict was `group-hierarchy.cs`. Task 702 deleted it as unused, and this branch had only a small edit in it. Keeping the deletion is right, because nothing in the code refers to it any more. Of the non-kanban files that changed since round 3, only three differ from master: `capabilities-emitter.cs`, `route-definition.cs` and `nuru-generator.model.cs`. All three combine task 702's trimming with this task's word-form list as expected. The restated goal still matches the task, so there is no misread to record.

I read the diff, the recorded results and the CI logs. I ran no build, tests, audit or targeted command. After the merge, the record shows a passing build, 28 passing tests in five files, and an audit with no failures.

**CI is not green yet.** Run 52105114664 on PR #522 tests the merged code, and its build, samples, test-multi and test-standalone jobs were still pending when I finished. It is the first full test run of the merged tree, so check it before merging. The branch is three commits behind master, and a trial merge was clean.

I added the round 4 disposition to `## Results` in `work.md` and left it unstaged.
