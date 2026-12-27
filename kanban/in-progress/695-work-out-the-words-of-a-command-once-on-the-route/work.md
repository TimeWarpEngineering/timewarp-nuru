## Goal (implementer restatement)

- Work out the words of a command once, on the route.
- Confirm first RR-x-06 at the places its corrected text lists.
- Give the route one list of word forms, the main form and each alias, each with its own score.
- The matcher, overlap check, help, completion and tool catalog all read it.
- RR-hosts-16: Name MCP tools from that list. Description text in a fluent route must not become part of the MCP tool name.
- Do not use PatternParser, which task 700 removes from the runtime.
- Change only what this card names. Stop before a release.

## Session

Confirmed RR-x-06 before editing. RouteDefinition splits the group for catalog, literals and positional matching. Both subset filters split it again. Help and argv rebuild prefixes, JSON checks and binding split aliases separately, and completion joins literals. Overlap builds alias routes but dispatch orders whole routes by primary specificity. MCP splits the pattern text and keeps later words of descriptions.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:49:55Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ae4bff71-1b7d-4b03-afe9-0a6662803108, max-turns 120, artifacts verdict.json — 2026-12-27T10:53:05Z

## Results

Each route now supplies its primary spelling and aliases with independent specificity scores. Dispatch and overlap checks agree on their order. JSON binding, help and completion use the same parsed segments and prefixes. Generated capabilities carry optional literal words so MCP names omit fluent descriptions. Older catalogs without those words retain a fallback for simple patterns.

### How to validate

Smoke by running the focused files below together with `./bin/dev test`. Expect `rb list` to beat a short parameterized alias, `rb --help` and JSON arguments to reach the aliased route, completion to offer `ship`, and the described fluent command to publish only `mh-show`.

- `./bin/dev build` passed with zero warnings and errors after fixing analyzer diagnostics.
- `./bin/dev test` passed all 71 tests in one sequential invocation.
  - `tests/timewarp-nuru-tests/routing/routing-29-multiword-group-alias.cs` passed 4.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed 11.
  - `tests/timewarp-nuru-tests/completion/completion-27-endpoint-protocol.cs` passed 14.
  - `tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs` passed 10.
  - `tests/timewarp-nuru-tests/help/help-01b-per-route-help-shared-prefix.cs` passed 8.
  - `tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs` passed 19.
  - `tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs` passed 5.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered a task store read failure and 103 unmatched written paths.

### Review

- Round 1 (effort 2, roster: general) reviewed 65f06b4d9. The restated goal matches the task, so there is no misread.
- Open: 3 suggestions (M1 to M3) and 1 nit (M4). Wontfix: 1 nit (M5, constructed trigger). No bugs.
- Disposition: pending a fix pass on M1, M2, M3 and M4. Findings are under `review/round-1/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
