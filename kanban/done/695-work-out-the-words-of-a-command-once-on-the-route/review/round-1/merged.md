# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e504a60fe7b1815dbf7ae83fde30e02cf54a85a6..65f06b4d9b181699d3ff74b6e56b43121c36cac1
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:100

Opportunity (deletion). `LegacyWords` keeps a second parser that works words out from the pattern text, which is what this card removes. Trigger: an `EndpointCapability` with null `LiteralWords`. In shipped code the MCP host only reads the in-process `nuruApp.CapabilitiesResponse` (nuru-mcp-server.cs:25, nuru-mcp-server-builder-extensions.cs:28), and the generator in this change always sets `LiteralWords`. The only callers that reach the fallback are the hand-built `Endpoint("deploy {env}", ...)` fixtures in mcphost-01b-tools-protocol.cs:76-83. Impact: a compatibility layer with no real caller, and it guesses. It stops at the first option token containing `|`, so any literal after that is dropped, and an option description without `|` handling can still leak words. Fix: delete `LegacyWords` and its Design line, read `endpointCapability.LiteralWords` only, and set `LiteralWords` in the test fixtures. Treat null as a clear error or as no words, and state which in the Design region. Keep the property nullable, because the search index deserializes documents from older CLIs. Recurrence: with one source of words, there is no second parser to drift.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/agent-invocation.md:80

Opportunity (documentation drift). Every generated `--capabilities` document now carries a `literalWords` array on every endpoint, and no document mentions it. This page says the members after `returnType` appear only when the route declares them, 'so other endpoints' documents are unchanged'. That is now false, because `literalWords` is always emitted, including as an empty array. The Design region in source/timewarp-nuru/capabilities/capabilities-response.cs:18 lists the null optional members and what null means, and it also omits `LiteralWords`. For this member, null means the document came from an older CLI, not 'not declared'. Fix: describe `literalWords` on this page (the main spelling's literal words including the group prefix, without parameters, options, descriptions or `--`; it is the source of the MCP tool name), correct the sentence, and add the member and its null meaning to the Design region.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/695-work-out-the-words-of-a-command-once-on-the-route/work.md:30

Opportunity (recorded results do not cover the change). The change deletes `EmitAliasMatch`, reorders dispatch per spelling, rewrites JSON attempt binding and changes every catalog. The recorded run is seven files and 71 tests. It leaves out the files that pin those paths: routing-28-group-alias.cs (group alias propagation), routing-37-unknown-options.cs (its header says an alias block must skip to its own label or a failed option guard loops), routing-41-argv-fuzz-property.cs, routing-33b and routing-34 (JSON binding with a literal after a parameter), and the capabilities tests (01, 02, 04, 08). By reading, the labels and binding look correct, so this is a gap in the record and not a suspected bug. The overlap check also now ranks each alias by its own score, and no test has a main spelling and an alias whose scores change the result. Fix: run those files with `./bin/dev test <files>` and record the counts. Add one case to generator-30-nuru-r003-overlap.cs, for example `.Map("remote list all").WithAlias("rl")` beside `.Map("rl {filter?}")`. NURU_R003 should now report the alias spelling `rl` as unreachable, where the old whole-route score gave no diagnostic.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:10

Opportunity (stale Design regions). This region says the group prefix is prepended by `RouteDefinition.PositionalMatchSegments`, which this change deleted. Two more places describe the old shape. route-help-emitter.cs:19 defines a route's literal prefix as group words plus pattern literals and does not say that alias spellings now answer `--help` and join shared-prefix help. route-matcher-emitter.alias-match.cs no longer matches aliases: its Purpose was updated to forwarding and positional array construction, but the file name still says alias-match and its Design region still says an alias route needs extra matching. Fix: point ir-group-builder at `RouteForm`, add the alias rule to the help emitter's Design region, remove the alias-match bullet, and rename the file for what it now holds.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/completion-data-extractor.cs:67

Violation, constructed. Completion offers a later parameter's values where a literal is expected. Trigger (constructed): a route with a second parameter after a middle literal, such as `move {from} to {mode}` with an enum `mode`. The command prefix is now only the leading literals (`move`), but the position still counts parameters only, so `move a <tab>` offers `mode` values where `to` belongs. Before this change the prefix was `move to`, which never matched valid input either, so completion for this shape was already wrong in a different way. The in-repo routes I found with a middle literal have only one parameter, and I found none with this shape. Impact: wrong completion candidates only; dispatch is not affected. Fix: count literals and parameters together when computing the position. Recurrence: a completion test with a middle literal. Constructed trigger, recorded once; does not block.

## Reviewer summary

I reviewed task 695 at 65f06b4d9 by reading the diff, the code it reaches, and the recorded results. I ran no gates and no targeted command.

The core change is sound. Each route now has one list of spellings (`RouteForm`), and each spelling has its own score. The argv matcher, overlap check, help, completion, JSON binding and the generated catalog all read that list. The separate alias matcher is gone, and both checklist items are done. MCP names for generated apps come from parsed literal words, without `PatternParser`. The restated goal matches the task, so there is no misread to record.

I found no bugs. Four findings are open:
- **M1:** the MCP host still has a second parser that reads words from the pattern text. No shipped path reaches it, only hand-built test fixtures.
- **M2:** the new `literalWords` member in `--capabilities` is undocumented, and one documentation sentence is now false.
- **M3:** the recorded test run leaves out the test files closest to the rewritten alias matching, JSON binding and catalog code. The new alias score in the overlap check has no test.
- **M4:** three Design regions and one file name still describe removed code.

M5 is a completion position error that needs a route shape I did not find in this repo. It is recorded once as wontfix.

The branch is 11 commits behind master. A trial merge reported no conflicts, and master's source changes do not touch the files changed here. No pull request exists yet, so there is no CI result. I added a Review section to `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
