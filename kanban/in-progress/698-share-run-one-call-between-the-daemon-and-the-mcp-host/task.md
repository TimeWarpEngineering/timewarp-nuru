# Share "run one call" between the daemon and the MCP host

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 663

## Checklist

- [ ] **RR-hosts-12:** The daemon and the MCP host each have their own copy of "run one call".

## What to do

- One method in `TimeWarp.Nuru` returns the closed result of task 663. Move the one `ConsoleRedirect` there too.

## Findings

### RR-hosts-12

- **Where:** `timewarp-nuru-daemon/nuru-daemon-server.session.cs:194-260`;
`timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:65-169`, `:278-290`; both `console-redirect.cs` files
- **Fix:** one method in core that takes the app, route, JSON arguments and options, and returns a `NuruForwardResult`.
  The daemon encodes it, and the MCP host maps it once for both paths. `ParseRenderedScalar` then serves both, and
  `WriteScalar`'s CLR switch can go. Move the one `ConsoleRedirect` to core.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T44 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
