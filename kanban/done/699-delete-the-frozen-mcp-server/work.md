## Goal (implementer restatement)

- Delete the frozen MCP server.
- RR-hosts-15: The frozen MCP server is still built and tested, and half of its example list points at missing files.
- Delete the project, its tests, its build and CI entries, and the embedded sample link.
- Delete `samples/examples.json` and the parts of `samples/overview.md`, the McpHost readme and `.agent/local/nuru-specific.md` that describe it.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Confirmed the server still embeds the fluent syntax sample, the build lists the project and CI compiles its tests. Of 58 manifest paths, 28 are missing. The solution, friend assembly generator and standalone test scripts also reference the server or its tests. McpHost remains active.

Round 1 identified three consequences of deleting the server. M1 restores the package ordering rationale. M2 corrects the migration, server and hosting notes. M3 removes the deleted consumer's instructions from both syntax references.

The friend assembly generator also picked up unrelated test and benchmark drift. Kept only the 11 deleted test assembly names out of each tracked list. The CI compiler still needs its existing CS0436 setting because TimeWarp.Nuru.Search exposes the same generated Mediator type. Removing the setting produced CS0436 during the filtered run, so the setting is unchanged and its comment now names Search.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:02:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 886f3679-e1af-4854-9c5e-305736dfd7ed, max-turns 200, artifacts verdict.json — 2026-12-27T11:04:41Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:10:05Z

## Results

Removed the frozen TimeWarp.Nuru.Mcp server, its tests and scripts, the sample manifest and the server's build and CI entries. Removed the server guidance from the sample overview, McpHost readme and local agent notes. Updated the migration guide and syntax samples, documented why older prereleases can no longer fetch examples, and restored the build order rationale. The separate McpHost package and its tests remain in the build and CI.

### How to validate

- Smoke by running the build and the McpHost tag in the CI runner. Expect McpHost to build and expose the registered tools, with no build or test step for the frozen server.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed for all seven projects with zero warnings. The repository build exercises the edited endpoint. The BuildCommand types found in standalone tests belong to a generator fixture and the shared DevCli package.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01-tools.cs` stopped before execution on existing TWA0023 naming errors in the unchanged standalone test. The CI runner compiles this file in multi-mode. The CLI supports tag filtering only for Jaribu, so the class filter attempt ran no tests.
- `NURU_CI_PHASE=multi ./bin/dev test tests/ci-tests/run-ci-tests.cs --filter-tag McpHost` passed after retaining the existing CS0436 setting. All 45 selected tests passed, including McpHostToolsTests. The filter skipped 2,365 tests.
- `ganda repo audit --fix` passed after removing the stale line-cap entry for the deleted test plan. 47 checks passed, zero failed, three warnings.

- Round 1 fix pass repeated the CLI install and seven-project build above successfully with zero warnings. No test files changed or were named in the findings. A comparison against HEAD confirmed that only comments changed in the three C# files.
- Smoke by opening the generated TimeWarp.Nuru package and comparing `build/net11.0` to the explicit includes in `timewarp-nuru.csproj`. Expect all 11 build task DLLs and dependencies. Verified all 11.
- Fix pass `ganda repo audit --fix` passed with 47 checks passed, zero failures and three warnings.

### Review disposition

Clean after two rounds with one general reviewer at effort 3, then effort 1. Round 1 raised two suggestions (M1, M2) and one nit (M3). All three are fixed, none is open or wontfix, and round 2 found nothing new. The framework and rounds are in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
