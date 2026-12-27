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

- Fix pass 2 addressed M1–M4. Removed the MCP pattern parser, documented the wire format, added a short-alias overlap regression and renamed the matcher partial to describe forwarding and positional arguments. M5 remains marked wontfix in round 1.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:01:18Z

- Verification found a conflict with origin/master at c776f85a9. Keep the filter-before-suffix assertions alongside the literal-word fallback cases and retain the current review history.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:04:42Z
- Conflict: verify found origin/master (c776f85a9) conflicting in tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T11:01:23Z

- Fix pass 3 addresses CI run 52099231767. The catalog and JSON dispatch both emit the same literal words. Check that only the mapping app registers the referenced command for JSON dispatch.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:26:09Z

- Fix pass 4 traced all 12 failures in [run 52101676710](https://github.com/TimeWarpEngineering/timewarp-nuru/actions/runs/52101676710) to the retired example server. CI tested d1ca4846f on base 9af1c7a75. Its GetExampleTool read the live master copy of samples/examples.json and received HTTP 404 without a cached manifest.
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, audit deferred to verify — 2026-12-27T11:50:44Z

- Resolved the conflict with origin/master (9aff56c53). Task 702 removed the unused GroupHierarchyBuilder. Its only task 695 edit read GroupWords, which remains on the route for active consumers.
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:59:05Z
- Conflict: verify found origin/master (17c13deed) conflicting in source/timewarp-nuru-analyzers/generators/models/group-hierarchy.cs; implement merges that commit and resolves (try 2 of 2) — 2026-12-27T11:50:48Z

## Results

Each route now supplies its primary spelling and aliases with independent specificity scores. Dispatch and overlap checks agree on their order. JSON binding, help and completion use the same parsed segments and prefixes. Generated endpoints publish the main spelling’s literal words, including group prefixes. MCP uses only these words to name tools, so descriptions cannot leak into names. Older catalogs still deserialize. Missing and empty word lists both produce the default tool name.

### How to validate

Smoke by running the focused files below together with `./bin/dev test`. Expect `rb list` to beat a short parameterized alias, `rb --help` and JSON arguments to reach the aliased route, completion to offer `ship`, and the described fluent command to publish only `mh-show`.

Initial implementation gates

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

Fix pass 2 gates

Smoke by running `./bin/dev build` and then `Configuration=Release ./bin/dev test` with the files below in one call. Expect NURU_R003 to identify `rl` as unreachable behind `rl {filter?}`, MCP to use the default name when words are absent, and generated catalogs to append `literalWords` after `returnType` for the test route. Legacy JSON must still deserialize with null words.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test` passed seven files initially. Retried the four failures with `Configuration=Release` so the stdin harness could load the build task. Corrected TWA0023 names in three capabilities files and reran capabilities-08 after updating its JSON member order assertion. All 108 tests passed across the final runs.
  - `tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs` passed 11.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed 11.
  - `tests/timewarp-nuru-tests/routing/routing-28-group-alias.cs` passed 7.
  - `tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs` passed 19.
  - `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` passed 5.
  - `tests/timewarp-nuru-tests/routing/routing-34-json-bind-invoke.cs` passed 10.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-01-basic.cs` passed 10.
  - `tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs` passed 5.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-02-integration.cs` passed 10.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-04-roundtrip.cs` passed 8.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-08-runtime-catalog.cs` passed 12.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 103 unmatched written paths.

Conflict resolution against origin/master (c776f85a9)

Smoke by running the protocol file below. Expect the second route to keep `deploy` when the first is filtered out, and missing or empty literal words to use the default tool name.

- `./bin/dev build` passed.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed all 12 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures. The three notices covered a separate live claim, an unreadable task store and 103 unmatched paths.

Fix pass 3 gates

Smoke by running the generator test below. Expect exactly one JSON route declaration for `ref-add` even when the catalog also includes its literal words.

- `./bin/dev build` passed with zero warnings and errors.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs` passed all 9 tests, including the discovery case from CI.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 103 unmatched written paths.

Fix pass 4 gates

No product change: [PR #523](https://github.com/TimeWarpEngineering/timewarp-nuru/pull/523) removed the manifest, its reader and the entire ExampleRetrieval suite together in 4e205fcdf. Task 695 leaves all three paths unchanged. A new PR check against current master picks up those deletions.

Smoke by checking the new PR merge tree for tests/timewarp-nuru-mcp-tests and running test-multi in CI. Expect no ExampleRetrieval cases or requests for the removed manifest. The local test can use a disk cache, so a local pass alone cannot confirm cold-cache behavior.

- `./bin/dev build` passed with zero warnings and errors.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-mcp-tests/mcp-01-example-retrieval.cs` passed all 12 tests on the task branch.
- `ganda repo audit --fix` refused the shrink-only line-cap baseline at 2026-12-27T11:50:39Z (46 passed, 1 failed, 3 warnings). The branch still lists tests/timewarp-nuru-mcp-tests/mcp-test-plan.md in .tools/timewarp/ganda/audit/line-cap-baseline.json. Current origin/master removed that entry with the test plan. Verify must bring in the newer base and repeat the audit.

Conflict resolution gates for 9aff56c53

Smoke by running the five files below in one sequential invocation. Expect nested prefixes and aliases to dispatch correctly and group help and capabilities to retain their hierarchy.

- `./bin/dev build` passed after `dotnet run --file tools/dev-cli/dev.cs -- self-install` refreshed the stale build list that referenced the removed MCP project.
- `Configuration=Release ./bin/dev test` passed all 28 tests.
  - `tests/timewarp-nuru-tests/routing/routing-27-nested-route-groups.cs` passed 4.
  - `tests/timewarp-nuru-tests/routing/routing-28-group-alias.cs` passed 7.
  - `tests/timewarp-nuru-tests/routing/routing-29-multiword-group-alias.cs` passed 4.
  - `tests/timewarp-nuru-tests/help/help-04-group-level-help.cs` passed 6.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-03-groups.cs` passed 7.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings.

### Review

- Round 1 (effort 2, roster: general) reviewed 65f06b4d9. The restated goal matches the task, so there is no misread.
- Open: 3 suggestions (M1 to M3) and 1 nit (M4). Wontfix: 1 nit (M5, constructed trigger). No bugs.
- Round 1 asked for a fix pass on M1, M2, M3 and M4. Findings are under `review/round-1/`.
- Round 2 (effort 2, roster: general) reviewed the delta 65f06b4d9..0c98509cf, including the merge of origin/master. M1 to M4 are fixed and there are no new findings.
- Final counts: 0 open. Fixed: 3 suggestions (M1 to M3) and 1 nit (M4). Wontfix: 1 nit (M5).
- Disposition: accepted-exceptions. M5 (completion after a middle literal) is a constructed trigger that no route in this repo has. Findings are under `review/round-2/`.
- Round 3 (roster: general) reviewed the delta 0c98509cf..1786bad3b, the generator-59 fix for CI run 52099231767. The new assertion does not weaken the check, and there are no new findings.
- Final counts after round 3 are unchanged: 0 open, 4 fixed (M1 to M4), 1 wontfix (M5). Disposition: accepted-exceptions. Findings are under `review/round-3/`.
- Round 4 (effort 1, roster: general) reviewed the delta 1786bad3b..0a204ea8d, fix pass 4 and the merge of origin/master (9aff56c53). All 12 failures in CI run 52101676710 are ExampleRetrieval cases that got HTTP 404 for the retired manifest, and the merge removes that suite. The merge keeps only task 695 edits on top of master, and there are no new findings.
- Final counts after round 4 are unchanged: 0 open, 4 fixed (M1 to M4), 1 wontfix (M5). Disposition: accepted-exceptions. Findings are under `review/round-4/`. CI run 52105114664 on the merged tree was still pending at review time.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
- Round 4: Done
