# Record beta.27 consumer verification and fix stale snippets

## Description

Record the required consumer verification for TimeWarp.Nuru 4.0.0-beta.27 in the GitHub release notes and correct the two verified stale MCP hosting snippets reported by that check. The release verdict passed; the snippet defects are documentation findings, not release blockers.

## Checklist

- [ ] Append the beta.27 `tw-nuru-verify` summary to the existing GitHub release body, preserving its current content.
- [ ] Correct the two stale MCP hosting examples at `documentation/user/features/mcp-hosting.md:17,50` against the published package APIs; avoid unrelated documentation changes.
- [ ] Re-run the docs-only consumer check and record results; normal audit fixes remain policy.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-21)

## Notes

The check summary is `artifacts/nuru-verify/4.0.0-beta.27/summary.md`: 45 release checks passed, with two broken snippets and 46 compiling snippets (85 fragments; 133 total). The aggregate docs verdict row is not a third defect. No existing open task mentions either verified snippet location/API.
