# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1535aa00bc349c824a669d4fb356ceb3a982913..f5740b402a2e3e8c3c51501a937fbd96d1644a41
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/build-command.cs:11

Opportunity. The Design region lost a constraint that still holds. The old text said timewarp-nuru builds before mcp so its first pack (GeneratePackageOnBuild) runs in its own step with the build-task payload present, and that the explicit payload includes in timewarp-nuru.csproj are a second guard. mcp was only the example. timewarp-nuru-mcphost, timewarp-nuru-daemon and timewarp-nuru-search all have a ProjectReference to timewarp-nuru, and source/Directory.Build.props:37 still packs on every Release build. The remaining text gives only the build-task ordering and says the DLLs are included 'via wildcard', but timewarp-nuru.csproj:141 says 'EXPLICIT paths, never wildcards'. Trigger (produced): someone reorders projectsToBuild using this region. Impact: the recorded reason for the order, which came from a shipped hollow package (kanban 461), is gone from the file that sets the order. Fix: restore the sentences with 'the projects that reference it (mcphost, daemon, search)' in place of mcp, and replace 'via wildcard' with the explicit includes. Recurrence: the existing NupkgLayoutCheck gate catches a hollow package at release; the comment only needs to be accurate.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/guides/migrating-to-3.0.md:172

Opportunity, documentation drift caused by this change. The guide says 'The source stays in source/timewarp-nuru-mcp and still builds; pass -p:NuruMcpPack=true to dotnet pack for a local package.' This commit deletes that project and property. Trigger (produced): a reader follows the 3.0 migration guide. Impact: the instruction points at a missing path. Related: the published prerelease server downloads samples/examples.json from raw.githubusercontent.com on master (get-example-tool.cs:221 before deletion), so once this merges its example list can no longer be fetched. documentation/user/tools/mcp-server.md:125 still offers 'Fetch working examples' for those prereleases. work.md noted the guide text and left it as outside the card, but no to-do card covers it, and the statement is false only because of this change. Fix: replace the last sentence of the guide section with one saying the source was removed from the repository. Add one sentence to the 'Not part of 3.0' note in mcp-server.md saying the source and the example manifest were removed, so example lookup no longer works. In documentation/user/features/mcp-hosting.md:10, drop the TimeWarp.Nuru.Mcp sentence or put it in the past tense, as was done in the McpHost readme. Leave documentation/changelog/betas-2026.md alone; it is history. Do not rewrite the wider server pages here. Recurrence: a documentation path check that fails on a repository path that does not exist (proposed).

### M3 — Severity: nit — Status: open

- Axis: general
- Location: samples/fluent/03-syntax/fluent-syntax-examples.cs:15

Opportunity. The card drops the embedded sample link, but the sample's end of the link remains. The header says 'This file is used by the TimeWarp.Nuru MCP Server', that the server extracts snippets from the #region blocks, and 'DO NOT ... Remove this file without updating Source/TimeWarp.Nuru.Mcp/Tools/GetSyntaxTool.cs'. That tool was deleted here. samples/endpoints/03-syntax/syntax.cs:9 makes the same claim. Trigger (produced): anyone editing either sample. Impact: they are told to keep region names and update a file for a consumer that no longer exists. Fix: delete the MCP server paragraphs from both headers, including line 7 of the fluent file ('for the MCP Server'). Keep the statement that the file must compile and serves as the syntax reference. The MCP: prefix on the region names may stay. Recurrence: none needed; the consumer is gone.

## Reviewer summary

Round 1 review of task 699 at f5740b402. The deletion is correct and complete. The server project, its tests and scripts, samples/examples.json, and the solution, build, CI, friend-assembly generator and audit-baseline entries are all gone. No code, project or CI file still references them. McpHost, its tests and the shared ModelContextProtocol package version remain. The implementer's restatement matches the card, so there is no misread to record.

Three findings are open, all in comments or documents that this change made wrong:
- M1: the build-command Design region lost the reason timewarp-nuru builds before the projects that reference it. The reason that remains is out of date.
- M2: the 3.0 migration guide still tells readers to pack the deleted project. The server pages also don't say that example lookup in older prereleases stops working once samples/examples.json leaves master.
- M3: two syntax samples still say the MCP server reads them, and one names a deleted file that must be updated first.

I ran no build, test or audit. The recorded results cover the change: a seven-project build with zero warnings, 45 McpHost-tagged CI tests passing from an assembly that compiles all CI tests, and an audit with zero failures. The full CI suite was not run locally, so CI still has to confirm it. The branch is 13 commits behind master. Those commits touch McpHost and its docs, including mcp-hosting.md, but none of the files this branch changes outside the kanban folder.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
