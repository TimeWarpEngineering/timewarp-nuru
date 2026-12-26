# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 53c5bc305488a75a058a9c88ae2d2d645a3cf1d3..4b5a2be3746f18e7069ac3f74cee36a100398fa2
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs:131

Opportunity. The new root-help behavior for a default route promoted only by Details had no test. Fixed in 303ee0d20: Should_promote_a_default_route_with_operation_details maps a [NuruRoute("")] operation with only Description and multiline Details. It asserts exit code 0, the summary, the Details text with its line break and indentation, and no Commands section. Removing the Details clause from IsPromotedRootDefault would fail this test.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/capabilities/capabilities-response.cs:134

Opportunity. Design regions no longer described the edited code, and Details sat before Title although the region says additions go last. Fixed in 303ee0d20: Details is now the last member of EndpointCapability. The Design regions of capabilities-response.cs, capabilities-emitter.cs, help-emitter.cs and nuru-mcp-tool-catalog.cs now describe Details and match the code.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/mcp-hosting.md:71

Opportunity, documentation drift. The reference docs and changelog did not mention the new details member or the new MCP description source. Fixed in 303ee0d20: mcp-hosting.md, the optional-member table in agent-invocation.md, the Capabilities section of neutral-contracts.md, and changelog.md [Unreleased] now cover them and agree with the code, including the blank-text rule.

## Reviewer notes

I reviewed the fix delta since round 1 (303ee0d20, plus the kanban landing commit 4b5a2be37) and reread the task's full source diff to check the updated Design regions and docs against the code.

M1: the new help-11 test covers the promotion rule and the root Details output.

M2: the member order and all four Design regions now match the implementation.

M3: the three docs and the changelog match the behavior of the extractor, emitters and MCP catalog.

The only product code change in the fix is the move of the Details property. It is set by name in the generated initializer, so the move changes only its position in the JSON. No CliOperationBinding mention remains in source, documentation or skills. The recorded results cover the fix delta: build passed, help-11 passed 7/7, and the audit had zero failures. I found no new issues.
