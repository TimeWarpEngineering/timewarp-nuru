# Record beta.27 consumer verification and fix stale snippets

## Description

Record the required consumer verification for TimeWarp.Nuru 4.0.0-beta.27 in the GitHub release notes and correct the two verified stale MCP hosting snippets reported by that check. The release verdict passed; the snippet defects are documentation findings, not release blockers.

## Checklist

- [x] Append the beta.27 `tw-nuru-verify` summary to the existing GitHub release body, preserving its current content.
- [x] Check the two MCP hosting snippets at `documentation/user/features/mcp-hosting.md:17,50` against the published package APIs; beta.28's full consumer check reports no doc defects, so no source documentation edits are needed.
- [x] Re-run the consumer check on beta.28 and record results; normal audit fixes remain policy.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-21)

## Notes

The check summary is `artifacts/nuru-verify/4.0.0-beta.27/summary.md`: 45 release checks passed, with two broken snippets and 46 compiling snippets (85 fragments; 133 total). The aggregate docs verdict row is not a third defect. No existing open task mentions either verified snippet location/API.

## Results

The beta.27 consumer summary was appended to the existing GitHub release body. After beta.28 was published, all five package IDs (Nuru, Daemon, DevCli, McpHost, Search) were verified on NuGet and the full consumer check passed: 45 passed, 0 failed, 0 N/A, 0 doc defects. The two beta.27 MCP snippet findings no longer reproduce with the beta.28 package set; no docs source change was required. Summary: `artifacts/nuru-verify/4.0.0-beta.28/summary.md`.

The beta.28 consumer summary was appended to its existing GitHub release body, preserving prior notes.
