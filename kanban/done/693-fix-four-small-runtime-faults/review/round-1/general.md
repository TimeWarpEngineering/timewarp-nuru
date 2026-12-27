# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 820e964b0af81f12e182a3a195dbe9ddd222775f..95a043115846d6b8af7eb40e19400d0d19fd00cd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full product and test diff against task.md and the goal restatement, plus the code it reaches: NuruApp ExecuteAsync, InvokeAsync and RenderAsync, the daemon and MCP host lease sites, the generator's exclusive-gate and enum-converter emitters, the JSON serializer context, and the CI multi-mode test globs. Gate ownership is now per app: RunAsync unions the caller's immutable gate set with any host-held gates and restores the original set in a finally block, and the lease removes only its own gate on dispose. RenderAsync with an explicit call context still copies the gates, which it needs because that context is no longer current. No use of the old HoldsExclusive flag remains. The comma check applies only to enums without [Flags], so flag combinations still parse. CanConvert covers derived exceptions, matching the context's stated guarantee. The counter moves before dispatch, and errors and duration are unchanged. The new tests exercise each fault, and the CI glob picks up the new test files, including the new serialization folder. No check was weakened: the removed RCS1174 baseline entry follows from removing the suppression itself. The recorded results cover the change. No findings.
