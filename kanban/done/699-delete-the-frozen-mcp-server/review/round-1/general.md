# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1535aa00bc349c824a669d4fb356ceb3a982913..f5740b402a2e3e8c3c51501a937fbd96d1644a41
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/build-command.cs:11

Opportunity. The Design region lost a constraint that still holds. The old text said timewarp-nuru builds before mcp so its first pack (GeneratePackageOnBuild) runs in its own step with the build-task payload present, and that the explicit payload includes in timewarp-nuru.csproj are a second guard. mcp was only the example. timewarp-nuru-mcphost, timewarp-nuru-daemon and timewarp-nuru-search all have a ProjectReference to timewarp-nuru, and source/Directory.Build.props:37 still packs on every Release build. The remaining text gives only the build-task ordering and says the DLLs are included 'via wildcard', but timewarp-nuru.csproj:141 says 'EXPLICIT paths, never wildcards'. Trigger (produced): someone reorders projectsToBuild using this region. Impact: the recorded reason for the order, which came from a shipped hollow package (kanban 461), is gone from the file that sets the order. Fix: restore the sentences with 'the projects that reference it (mcphost, daemon, search)' in place of mcp, and replace 'via wildcard' with the explicit includes. Recurrence: the existing NupkgLayoutCheck gate catches a hollow package at release; the comment only needs to be accurate.

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/guides/migrating-to-3.0.md:172

Opportunity, documentation drift caused by this change. The guide says 'The source stays in source/timewarp-nuru-mcp and still builds; pass -p:NuruMcpPack=true to dotnet pack for a local package.' This commit deletes that project and property. Trigger (produced): a reader follows the 3.0 migration guide. Impact: the instruction points at a missing path. Related: the published prerelease server downloads samples/examples.json from raw.githubusercontent.com on master (get-example-tool.cs:221 before deletion), so once this merges its example list can no longer be fetched. documentation/user/tools/mcp-server.md:125 still offers 'Fetch working examples' for those prereleases. work.md noted the guide text and left it as outside the card, but no to-do card covers it, and the statement is false only because of this change. Fix: replace the last sentence of the guide section with one saying the source was removed from the repository. Add one sentence to the 'Not part of 3.0' note in mcp-server.md saying the source and the example manifest were removed, so example lookup no longer works. In documentation/user/features/mcp-hosting.md:10, drop the TimeWarp.Nuru.Mcp sentence or put it in the past tense, as was done in the McpHost readme. Leave documentation/changelog/betas-2026.md alone; it is history. Do not rewrite the wider server pages here. Recurrence: a documentation path check that fails on a repository path that does not exist (proposed).

### M3 — Severity: nit — Status: open

- Location: samples/fluent/03-syntax/fluent-syntax-examples.cs:15

Opportunity. The card drops the embedded sample link, but the sample's end of the link remains. The header says 'This file is used by the TimeWarp.Nuru MCP Server', that the server extracts snippets from the #region blocks, and 'DO NOT ... Remove this file without updating Source/TimeWarp.Nuru.Mcp/Tools/GetSyntaxTool.cs'. That tool was deleted here. samples/endpoints/03-syntax/syntax.cs:9 makes the same claim. Trigger (produced): anyone editing either sample. Impact: they are told to keep region names and update a file for a consumer that no longer exists. Fix: delete the MCP server paragraphs from both headers, including line 7 of the fluent file ('for the MCP Server'). Keep the statement that the file must compile and serves as the syntax reference. The MCP: prefix on the region names may stay. Recurrence: none needed; the consumer is gone.

## Reviewer notes

Read the full diff outside the deleted files, the deleted project file and the parts of the example and cache tools that fetch from GitHub, the task card, and the restatement and results in work.md. Searched the tree for the project, test and script names, examples.json, the pack property and the tool class names.

Completeness: every place the card names is handled. The change also correctly covers places the card did not name: the solution file, the friend-assembly generator and its two generated lists, the two standalone scripts, and the audit baselines. No project, runfile, workflow or CI file still references the server.

Correctness: the CI project keeps McpHost, daemon and search. The ModelContextProtocol version is still used by McpHost, and Microsoft.Extensions.Hosting by the benchmarks. The CS0436 suppression stays with a new reason naming TimeWarp.Nuru.Search. That is consistent with the code, since Search grants friend access to run-ci-tests, and work.md records the error seen when the setting was removed. The baseline edits only remove entries for deleted files, so no check was weakened.

Plan match: the restatement agrees with the card. The recorded build, tagged CI run and audit cover the change, and the standalone McpHost test's naming errors are recorded as existing in an unchanged file.

Conclusion: no behavior defect. Three open findings concern text this change made inaccurate: the build-order rationale (M1), the user documentation (M2) and the sample headers (M3).
