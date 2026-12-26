# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e3f9f754cb342d69b6ab180a380cfee72e113a36..53c5bc305488a75a058a9c88ae2d2d645a3cf1d3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs:237

Opportunity. The new root-help behavior has no test. Trigger: a root default route, for example [NuruRoute("")] plus [Operation(..., Details = "...")], with no parameters, options or examples. IsPromotedRootDefault now promotes it because Details is set, and EmitPromotedDescriptions (lines 251-257) prints Details on the root page. The new tests cover only a named command's help, the generated catalog and the MCP description, and nothing under tests/timewarp-nuru-tests/help uses operation Details. Impact: a regression in the promotion rule or the root Details output would pass every recorded test. Fix: add a case to tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs with a description-and-Details default route. Assert that root --help prints the summary and the multiline Details, and lists no blank command row. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs:13

Opportunity. Design regions no longer describe the code this change edited. (1) help-emitter.cs:9-13 lists what root help prints and says a default route is promoted for parameters, options or examples; Details now also promotes it and is printed there. (2) capabilities-response.cs:8 says catalog additions go last, but Details was inserted before Title (line 132), and the list of null optional members at lines 15-16 omits Details. (3) capabilities-emitter.cs:14 lists the optional members set only when declared and omits Details. (4) nuru-mcp-tool-catalog.cs explains every other tool field but not that the description is the summary, a blank line, then Details. Impact: Design regions are the intent source later reviews rely on, and one stated rule is now broken by member order. Fix: move Details after Title in EndpointCapability and update the four Design regions. Recurrence: none automated; this is region upkeep in the same change.

### M3 — Severity: suggestion — Status: open

- Location: documentation/user/features/mcp-hosting.md:71

Opportunity, documentation drift. Only neutral-contracts.md:11 was updated. mcp-hosting.md:71 still gives the MCP tool description source as "The route description", but it is now the description followed by [Operation(Details)]. The table of optional endpoint members in agent-invocation.md (lines 82-87) does not list the new details member, and neutral-contracts.md:154 lists the members added to an endpoint without it. changelog.md [Unreleased] has no entry for the new public EndpointCapability.Details, the help and MCP text, or the blank Description rule, although earlier catalog additions such as Title have entries. Impact: a reader of the --capabilities or MCP reference does not learn that details exists. Fix: update those two tables and the neutral-contracts.md sentence, and add one changelog entry. Recurrence: none automated.

## Reviewer notes

Reviewed the full diff against origin/master, the task spec, the implementer's restatement and the recorded results, plus the code the change reaches: attribute extraction, RouteDefinition, the capabilities, root-help and route-help emitters, string escaping, FilterByGroup, the MCP tool catalog and the capabilities docs.

Correctness: Details flows from the [Operation] attribute through RouteIdentity and RouteDefinition to EndpointCapability.Details, per-route help, promoted root help and the MCP tool description. EscapeForStringLiteral covers quotes, backslashes, tabs, CR, LF and the Unicode line separators, so multiline text emits valid literals. FilterByGroup reuses the endpoint instances, so filtered catalogs keep Details. Blank operation Description and Details become null, while an explicit empty [NuruRoute] description still clears the operation's description, as the Design region states. The MCP description handles a missing summary, missing details and both present.

Tests: the generator test sets Description, Details, Group and Title and checks that each reaches the output, as the card asks. The lambda renames in the MCP test file follow TWA0023 and weaken no assertion. The BannedSymbols.txt edit only corrects a skill name in a message. The root-help branch is untested (M1).

The restatement matches the task, and all three CliOperationBinding mentions are gone. Remaining issues are stale Design regions (M2) and documentation drift (M3).

Observation, not a finding: Details prints flush left in help while the summary is indented two spaces. The test asserts the text as written, and the documentation promises only that line breaks are preserved.

No build, test, audit or targeted command was run.
