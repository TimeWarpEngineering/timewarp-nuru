# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 53c5bc305488a75a058a9c88ae2d2d645a3cf1d3..4b5a2be3746f18e7069ac3f74cee36a100398fa2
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs:131

Opportunity. The new root-help behavior for a default route promoted only by Details had no test. Fixed in 303ee0d20: Should_promote_a_default_route_with_operation_details maps a [NuruRoute("")] operation with only Description and multiline Details. It asserts exit code 0, the summary, the Details text with its line break and indentation, and no Commands section. Removing the Details clause from IsPromotedRootDefault would fail this test.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/capabilities/capabilities-response.cs:134

Opportunity. Design regions no longer described the edited code, and Details sat before Title although the region says additions go last. Fixed in 303ee0d20: Details is now the last member of EndpointCapability. The Design regions of capabilities-response.cs, capabilities-emitter.cs, help-emitter.cs and nuru-mcp-tool-catalog.cs now describe Details and match the code.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:71

Opportunity, documentation drift. The reference docs and changelog did not mention the new details member or the new MCP description source. Fixed in 303ee0d20: mcp-hosting.md, the optional-member table in agent-invocation.md, the Capabilities section of neutral-contracts.md, and changelog.md [Unreleased] now cover them and agree with the code, including the blank-text rule.

## Reviewer summary

Round 2 review of task 651 at 4b5a2be37. All three round 1 findings (M1, M2, M3) are fixed, and I found nothing new. The disposition is clean.

The fix commit 303ee0d20 does three things:
- It adds a root-help test for a default route that has only a summary and Details.
- It moves EndpointCapability.Details after Title and updates the four Design regions.
- It documents the details member and the MCP tool description source, with a changelog entry.

The implementer's restatement still matches the task, so I recorded no misread.

I ran no build, tests or audit. I relied on the implementer's record for the fix pass: build passed, help-11 passed 7/7, and the audit had zero failures across 48 checks, with warnings for one unreadable live task and 104 unmatched paths. The full CI test run is not in that record and is left to CI.

I added the round 2 disposition to the Results section of work.md and left it unstaged for the host.
