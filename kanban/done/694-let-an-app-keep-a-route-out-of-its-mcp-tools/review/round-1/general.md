# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3afcda1dd7a1619c49ff4fe239f53a990b87c74d..c1af691dc87dd36d3f5f3a1634a6499c09102261
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/user/features/mcp-hosting.md:228

Opportunity (documentation drift). The new public option `NuruMcpHostOptions.RouteFilter` is not documented anywhere a package user looks. Trigger (produced): an app author, Roslynk first, reads the Filtering section to keep one route out of the MCP tools and finds only `GroupFilter`, which can only keep one group. `changelog.md` [Unreleased] also has no entry, although comparable public additions are listed there (for example 651 and 508-016). Impact: the option this task exists to provide is not discoverable, so apps keep copying the host body. Fix: in the Filtering section, add a short paragraph and example, such as `.WithNuruTools(nuruApp, options => options.RouteFilter = endpoint => !endpoint.LocalOnly)`. Say that the filter runs after `GroupFilter`, that excluded routes are not listed, cannot be called and do not reserve a tool name, and that it is set on the options object (`WithNuruTools`, `RunStdioAsync`), not on `AddMcpRoute`. Add one line under [Unreleased] / Added in `changelog.md` with the task id. Make no code change. Recurrence: none proposed; this is a judgment check at review.

## Reviewer notes

Reviewed the full diff against origin/master, the catalog, options, server, invoker clone and `WithNuruTools` code it reaches, the changed tests, the task spec, the recorded results, and the original RR-hosts-11 finding in task 643. Correctness: `CreateTools` is the single source of tools for every transport, so the predicate applies everywhere, and it runs before the name set is touched, so an excluded route cannot push a `_2` suffix onto a published one. Only an explicit false excludes a route, and `Clone` carries the property. The built-in `mcp` route takes compile-time constants only, and the options Design region states that the remaining options are runtime-only, so leaving `AddMcpRoute` unchanged is consistent. Tests: one covers name reservation with two colliding routes; the other covers exclusion combined with a group filter over the protocol. Its empty-list assertion is meaningful because a neighboring test shows the same group publishes one tool without the predicate. No check was weakened. The goal restatement matches the task. The only gap is documentation: the option is absent from the hosting guide and the changelog (M1).
