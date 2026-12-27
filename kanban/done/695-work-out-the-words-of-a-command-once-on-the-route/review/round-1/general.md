# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e504a60fe7b1815dbf7ae83fde30e02cf54a85a6..65f06b4d9b181699d3ff74b6e56b43121c36cac1
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` keeps a second parser that works words out from the pattern text, which is what this card removes. Trigger: an `EndpointCapability` with null `LiteralWords`. In shipped code the MCP host only reads the in-process `nuruApp.CapabilitiesResponse` (nuru-mcp-server.cs:25, nuru-mcp-server-builder-extensions.cs:28), and the generator in this change always sets `LiteralWords`. The only callers that reach the fallback are the hand-built `Endpoint("deploy {env}", ...)` fixtures in mcphost-01b-tools-protocol.cs:76-83. Impact: a compatibility layer with no real caller, and it guesses. It stops at the first option token containing `|`, so any literal after that is dropped, and an option description without `|` handling can still leak words. Fix: delete `LegacyWords` and its Design line, read `endpointCapability.LiteralWords` only, and set `LiteralWords` in the test fixtures. Treat null as a clear error or as no words, and state which in the Design region. Keep the property nullable, because the search index deserializes documents from older CLIs. Recurrence: with one source of words, there is no second parser to drift.

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). Every generated `--capabilities` document now carries a `literalWords` array on every endpoint, and no document mentions it. This page says the members after `returnType` appear only when the route declares them, 'so other endpoints' documents are unchanged'. That is now false, because `literalWords` is always emitted, including as an empty array. The Design region in source/timewarp-nuru/capabilities/capabilities-response.cs:18 lists the null optional members and what null means, and it also omits `LiteralWords`. For this member, null means the document came from an older CLI, not 'not declared'. Fix: describe `literalWords` on this page (the main spelling's literal words including the group prefix, without parameters, options, descriptions or `--`; it is the source of the MCP tool name), correct the sentence, and add the member and its null meaning to the Design region.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:30

Opportunity (recorded results do not cover the change). The change deletes `EmitAliasMatch`, reorders dispatch per spelling, rewrites JSON attempt binding and changes every catalog. The recorded run is seven files and 71 tests. It leaves out the files that pin those paths: routing-28-group-alias.cs (group alias propagation), routing-37-unknown-options.cs (its header says an alias block must skip to its own label or a failed option guard loops), routing-41-argv-fuzz-property.cs, routing-33b and routing-34 (JSON binding with a literal after a parameter), and the capabilities tests (01, 02, 04, 08). By reading, the labels and binding look correct, so this is a gap in the record and not a suspected bug. The overlap check also now ranks each alias by its own score, and no test has a main spelling and an alias whose scores change the result. Fix: run those files with `./bin/dev test <files>` and record the counts. Add one case to generator-30-nuru-r003-overlap.cs, for example `.Map("remote list all").WithAlias("rl")` beside `.Map("rl {filter?}")`. NURU_R003 should now report the alias spelling `rl` as unreachable, where the old whole-route score gave no diagnostic.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). This region says the group prefix is prepended by `RouteDefinition.PositionalMatchSegments`, which this change deleted. Two more places describe the old shape. route-help-emitter.cs:19 defines a route's literal prefix as group words plus pattern literals and does not say that alias spellings now answer `--help` and join shared-prefix help. route-matcher-emitter.alias-match.cs no longer matches aliases: its Purpose was updated to forwarding and positional array construction, but the file name still says alias-match and its Design region still says an alias route needs extra matching. Fix: point ir-group-builder at `RouteForm`, add the alias rule to the help emitter's Design region, remove the alias-match bullet, and rename the file for what it now holds.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`. The command prefix is now only the leading literals (`move`), but the position still counts parameters only, so `move a <tab>` offers `mode` values where `to` belongs. Before this change the prefix was `move to`, which never matched valid input either, so completion for this shape was already wrong in a different way. The in-repo routes I found with a middle literal have only one parameter, and I found none with this shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Constructed trigger, recorded once; does not block.

## Reviewer notes

I reviewed the whole diff against the task, the restated goal and the recorded results, then followed it into the code that consumes it.

Correctness: `RouteForm` expands group words and aliases into parsed segments once per route instance. The weak table is keyed by reference, so copies with a stripped prefix get their own forms and record equality is unaffected. Parameter and option segments keep their object identity, so JSON slots still bind by reference. Dispatch keeps the declaring route's index for handlers, forwarding and JSON binding, and sorts each spelling by its own score with stable ties in the same base order the overlap check uses. Each spelling has its own skip label, so an alias option guard does not jump into the main block. JSON dispatch still picks its winner by matched literal count, as its Design region says. Raw catch-all aliases go through the same swap and restore of `routeArgs` as the main spelling. `FilterByGroup` keeps the endpoint objects, so the new words survive filtering.

Task fit: the matcher, overlap check, help, completion and tool catalog read the one list, as the card asks. MCP names no longer include fluent descriptions, and `PatternParser` is not used. The restatement matches the task, so there is no misread.

Conclusion: no bugs. What remains is an unneeded text-parsing fallback in the MCP host (M1), an undocumented catalog member (M2), a thin test record with no test for alias ranking in the overlap check (M3), and stale Design regions (M4). M5 is a constructed completion case recorded as wontfix. I ran no gates or targeted commands.
