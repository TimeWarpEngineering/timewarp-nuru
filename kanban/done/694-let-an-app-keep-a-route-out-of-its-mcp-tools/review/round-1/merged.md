# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3afcda1dd7a1619c49ff4fe239f53a990b87c74d..c1af691dc87dd36d3f5f3a1634a6499c09102261
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:228

Opportunity (documentation drift). The new public option `NuruMcpHostOptions.RouteFilter` is not documented anywhere a package user looks. Trigger (produced): an app author, Roslynk first, reads the Filtering section to keep one route out of the MCP tools and finds only `GroupFilter`, which can only keep one group. `changelog.md` [Unreleased] also has no entry, although comparable public additions are listed there (for example 651 and 508-016). Impact: the option this task exists to provide is not discoverable, so apps keep copying the host body. Fix: in the Filtering section, add a short paragraph and example, such as `.WithNuruTools(nuruApp, options => options.RouteFilter = endpoint => !endpoint.LocalOnly)`. Say that the filter runs after `GroupFilter`, that excluded routes are not listed, cannot be called and do not reserve a tool name, and that it is set on the options object (`WithNuruTools`, `RunStdioAsync`), not on `AddMcpRoute`. Add one line under [Unreleased] / Added in `changelog.md` with the task id. Make no code change. Recurrence: none proposed; this is a judgment check at review.

## Reviewer summary

Round 1 review of task 694 at c1af691dc. The change adds `NuruMcpHostOptions.RouteFilter`, a predicate that `NuruMcpToolCatalog.CreateTools` applies after the group filter and before tool names are assigned. I found no defect in the code. Stdio, stream-pair and `WithNuruTools` hosting all build their tools through `CreateTools`, so an excluded route is neither listed nor in the tool collection that calls are served from. `Clone` copies the new property, and a null predicate keeps today's behavior. The implementer's goal restatement matches the task, so there is no misread to record.

One suggestion is open (M1): the public option is missing from the Filtering section of the MCP hosting guide and from the changelog, so app authors such as Roslynk have no way to find it outside the source.

I ran no build, tests or audit. The recorded results (build passed, 11 of 11 tests in the changed file, audit with zero failures) cover the change. I did not check Roslynk's own copy because no checkout turned up in the one location I searched; deleting that copy is separate work in that repo. The branch is 3 commits behind master, and those commits touch only kanban files.

## Reviewer detail

fix pass needed for open findings M1
