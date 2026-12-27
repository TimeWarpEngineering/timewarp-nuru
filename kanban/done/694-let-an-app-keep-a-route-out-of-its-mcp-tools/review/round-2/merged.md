# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c1af691dc87dd36d3f5f3a1634a6499c09102261..efcf1b31ba90d7916b6b9465a9d384d2a0d2f606
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:230

Opportunity (documentation drift). The new public option `NuruMcpHostOptions.RouteFilter` was missing from the hosting guide and the changelog, so app authors could not discover it. Fixed in 94bdb61f0: the Filtering section now has a paragraph and example covering filter order, the effect of exclusion and where the option can be set, and `changelog.md` has an [Unreleased] / Added entry with the task id. The example correctly uses `endpoint.LocalOnly != true` because the property is `bool?`.

## Reviewer summary

Round 2 review of task 694 at efcf1b31b. The fix pass changed only documentation, and it resolves M1. The Filtering section of the MCP hosting guide now explains `NuruMcpHostOptions.RouteFilter` with an example, and the changelog has an Unreleased entry that links to it.

I checked the new text against the source. `LocalOnly` is a nullable bool, so the example's `endpoint.LocalOnly != true` is correct, and the form I suggested in round 1 (`!endpoint.LocalOnly`) would not have compiled. The guide's statements about filter order, unlisted and uncallable routes, tool names and where the option can be set all match the code. I found no new defects, and no code or tests changed since round 1.

I ran no build, tests or audit. The recorded results cover the fix pass: build passed, and the audit had zero failures with the same two warnings as before. The goal restatement still matches the task, so there is no misread to record. I added the clean disposition to the kitchen's work.md and left it unstaged for the host.

The branch is behind master by the task 691 option-scanner work. That work touches different source files, and a trial merge reported no conflicts. Deleting Roslynk's own copy of the filter remains separate work in that repo.
