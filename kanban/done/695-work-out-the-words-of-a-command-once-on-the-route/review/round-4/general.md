# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 9aff56c53538fbb8e3f1b75964bfb2772c363ad1..0a204ea8dfddc652d61b8ef02a51ac00a50e059f
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` kept a second parser that worked words out from the pattern text. Fixed in 01a8b552f: the method is deleted and `GetToolName` reads only `endpointCapability.LiteralWords`. Null and empty lists both name the default route. The round 4 delta does not touch this file, and no reference to `LegacyWords` remains.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). `literalWords` was undocumented and one sentence on this page was false. Fixed in 01a8b552f: the page describes the member, the empty array and the null from older CLIs, and the false sentence is replaced. The merge in round 4 keeps this text.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:47

Opportunity (recorded results did not cover the change). Fixed in fix pass 2, which records passing runs of the missing routing, capabilities, generator-30 and mcphost files. For the round 4 merge, the record adds a build, five test files (28 passed) and an audit with zero failures.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). Fixed in 01a8b552f: ir-group-builder names `RouteForm`, the help emitter's Design region covers alias spellings, and the matcher partial is renamed to route-matcher-emitter.forwarding-and-positionals.cs. After the merge, no source file refers to the deleted members or to the removed `GroupHierarchyBuilder`. The changelog still names them as history, which is correct.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`; no route found in this repo has that shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Wontfix rationale: constructed trigger, recorded once in round 1; does not block.

## Reviewer notes

Reviewed the delta 1786bad3b..0a204ea8d: fix pass 4 (a kanban record with no product change) and the merge of origin/master at 9aff56c53, which brings in tasks 699 and 702.

CI diagnosis: the failed log of run 52101676710 shows 12 failures, all in the ExampleRetrieval suite and all HTTP 404 for the examples manifest. This matches the implementer's record. The suite, its server project and its include in tests/ci-tests/Directory.Build.props were removed by master and are gone from the merged tree. The tests went away because the product they covered was deleted on master, so this is not a weakened check.

Merge: the conflicts were work.md and the modify/delete of group-hierarchy.cs. Keeping the deletion is correct, because no code refers to GroupHierarchyBuilder or GroupNode. Among the non-kanban files in the delta, only capabilities-emitter.cs, route-definition.cs and nuru-generator.model.cs differ from master. In those files task 702's typed MessageType and removed pipeline data sit alongside this task's WordForms and LiteralWords. RouteForm copies the route with `with`, so the removed constructor parameters do not affect it.

Record: work.md covers the merge with a build, 28 tests in five files and an audit with zero failures. The mcphost, completion and overlap tests were not rerun locally after the merge, so the pending CI run 52105114664 is what covers them. A trial merge with the current origin/master was clean.

Conclusion: no new findings. M1 to M4 remain fixed and M5 remains wontfix. No gates or targeted commands were run.
