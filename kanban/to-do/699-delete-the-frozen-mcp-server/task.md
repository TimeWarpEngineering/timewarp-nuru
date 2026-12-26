# Delete the frozen MCP server

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-15:** The frozen MCP server is still built and tested, and half of its example list points at missing files.

## What to do

- Delete the project, its tests, its build and CI entries, `samples/examples.json`, and the parts of `samples/overview.md`, the McpHost
  readme and `.agent/local/nuru-specific.md` that describe it.

## Findings

### RR-hosts-15

- **Where:** `timewarp-nuru-mcp/`; `tests/timewarp-nuru-mcp-tests/`; `tools/dev-cli/endpoints/build-command.cs:88`;
`tests/ci-tests/Directory.Build.props:213`, `:291`
- **Fix:** delete the project, its tests, the `build-command.cs` and CI entries, and the embedded sample link. Drop the
  warning about it from the McpHost readme and from `.agent/local/nuru-specific.md`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T45 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
