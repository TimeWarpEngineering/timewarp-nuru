# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c1af691dc87dd36d3f5f3a1634a6499c09102261..efcf1b31ba90d7916b6b9465a9d384d2a0d2f606
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/mcp-hosting.md:230

Opportunity (documentation drift). The new public option `NuruMcpHostOptions.RouteFilter` was missing from the hosting guide and the changelog, so app authors could not discover it. Fixed in 94bdb61f0: the Filtering section now has a paragraph and example covering filter order, the effect of exclusion and where the option can be set, and `changelog.md` has an [Unreleased] / Added entry with the task id. The example correctly uses `endpoint.LocalOnly != true` because the property is `bool?`.

## Reviewer notes

Reviewed the delta since round 1 (c1af691dc..efcf1b31b): the hosting guide, the changelog entry and the kitchen record. Compared each new documentation claim with the source. `CreateTools` applies `RouteFilter` after `GroupFilter` and before a name is reserved. `EndpointCapability.LocalOnly` is `bool?`, so the example's comparison is valid. `WithNuruTools` takes a configure action and `RunStdioAsync` takes an options object, as the guide says. The `AddMcpRoute` limitation matches the guide's own description and the options Design region. The changelog link targets the existing Filtering heading. No code or tests changed in the delta, and the recorded fix-pass build and audit results cover a documentation-only change. M1 is fixed and there are no new findings.
