# Let an app keep a route out of its MCP tools

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-11:** An app cannot keep a route out of its MCP tools.

## What to do

- Add a route filter to `NuruMcpHostOptions`, applied where the tool list is built. Roslynk can then delete its own copy.

## Findings

### RR-hosts-11

- **Where:** `timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:47-54`;
`timewarp-nuru-mcphost/nuru-mcp-host-options.cs:26-44`; `timewarp-nuru-mcphost/nuru-mcp-server.cs:48-68`, `:84-97`
- **Fix:** add a route predicate to `NuruMcpHostOptions`, applied in `CreateTools`. Roslynk's copy can then be deleted.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T40 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
