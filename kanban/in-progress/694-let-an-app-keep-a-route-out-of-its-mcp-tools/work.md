## Goal (implementer restatement)

- Let an app keep a route out of its MCP tools (RR-hosts-11).
- Add a route predicate to `NuruMcpHostOptions`, applied in `CreateTools` where the tool list is built. Roslynk can then delete its own copy.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Verified the options expose only a group filter and the catalog names every remaining endpoint. The server passes options through to the catalog for both transports, so filtering there covers both.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:34:50Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0082527e-090f-4582-8a06-037edd31f2bb, max-turns 80, artifacts verdict.json — 2026-12-27T10:36:23Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:39:23Z

## Results

Apps can set `NuruMcpHostOptions.RouteFilter` to decide which routes to publish as MCP tools. The catalog applies the predicate after group selection and before assigning names, so excluded routes cannot force a suffix onto a published tool. Leaving the predicate unset preserves existing behavior.

### How to validate

- Smoke with `./bin/dev build`. Passed after moving the filter explanation to the Design region (TWA0053).
- Run `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs`. All 11 tests passed.
- Expect an empty `tools/list` when the only route in the selected group is excluded. When the first of two deploy routes is excluded, expect the second to be named `deploy`.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 103 unmatched paths.

- Fix pass M1 — `./bin/dev build` passed. No test files changed or were named in M1. Follow the changelog link to Filtering and expect the example to keep unmarked routes while excluding local-only routes.
- Fix pass `ganda repo audit --fix` passed 48 checks with zero failures and the same two warnings.

## Review

- Round 1: Blocked — open M1
- Addressed M1 in the MCP hosting guide and Unreleased changelog. The example uses `LocalOnly != true` because the flag is nullable.
- Round 2: Done
- Disposition: clean after 2 rounds. See `review/review-framework.md` and `review/round-2/merged.md`.
