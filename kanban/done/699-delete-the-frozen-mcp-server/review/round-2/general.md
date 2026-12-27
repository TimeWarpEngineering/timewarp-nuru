# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f5740b402a2e3e8c3c51501a937fbd96d1644a41..4246eb18748a11696bc1af50a9775051eeff44fb
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/build-command.cs:11

Opportunity. The Design region had lost the reason timewarp-nuru builds before the projects that reference it, and it said the build-task DLLs were included via wildcard. Fixed in a6ca6c5b5: the region names mcphost, daemon and search, gives the GeneratePackageOnBuild reason with task 461, and describes the explicit DLL includes as the second guard. This matches the projectsToBuild order, the ProjectReference entries and the packaging comment in timewarp-nuru.csproj.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/guides/migrating-to-3.0.md:172

Opportunity, documentation drift. The migration guide told readers to pack the deleted project, and the server page did not say that example lookup stops working. Fixed in a6ca6c5b5: the guide says the server source was removed, the note in mcp-server.md says example lookup no longer works in older prereleases because the source and samples/examples.json are gone, and mcp-hosting.md no longer mentions the frozen server.

### M3 — Severity: nit — Status: fixed

- Location: samples/fluent/03-syntax/fluent-syntax-examples.cs:13

Opportunity. Both syntax sample headers still described the deleted MCP server as their consumer, and the fluent one named a deleted file to update. Fixed in a6ca6c5b5: both headers now say only that the file is a syntax reference and must compile. The MCP: region prefixes stay, as round 1 allowed.

## Reviewer notes

Reviewed the delta since round 1: fix commit a6ca6c5b5 and the kanban commits around it. Compared the new build-order comment with the projectsToBuild list, the project references under source/, the Release pack setting in source/Directory.Build.props and the explicit includes in timewarp-nuru.csproj. It is accurate.

Compared the new example-lookup note with the deleted get-example tool, which fetched its manifest and samples from GitHub. The note is right that lookup stops working once the manifest is gone.

Searched the tree for the deleted project, pack property, manifest and tool names. What remains is dated workspace reports, release posts, and user pages that describe the package as frozen or cover older prereleases. No code, project or CI file refers to the deleted server.

The restatement still matches the card, so there is no misread to record. The recorded build, package check and audit cover a delta that changes only comments and documentation. A trial merge with the local master had no conflicts.

Conclusion: M1, M2 and M3 are fixed, with no new findings.
