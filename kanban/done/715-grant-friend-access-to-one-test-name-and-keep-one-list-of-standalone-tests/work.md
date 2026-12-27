## Goal (implementer restatement)

- Grant friend access to one test name, and keep one list of standalone tests.
- RR-package-10: Shipped assemblies name 374 test programs as friends.
- Set one `AssemblyName` for all test runfiles in `tests/Directory.Build.props`, and grant that name.
- Delete the script and the three files.
- `devcli-consumer-check` keeps its own name, and so has no grant.
- RR-surface-11: A test file can be taken out of one CI phase and forgotten in the other.
- Let the runner read the list from the props file.
- Keep only the three files that run in both phases as extra entries.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Task 715, claimed worktree, 2026-12-27. Compared the runner paths with the XML includes before editing.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T14:02:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 11e36d38-a637-4e6c-826a-8998c02f7414, max-turns 200, artifacts verdict.json — 2026-12-27T14:04:57Z

Fix pass 2 addresses round 1 findings M1–M3. Compile the standalone driver, cover the routing-37 standalone assertion and update the NURU_A003 guidance.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:08:31Z

## Spec corrections

- “Delete the script and the three files.” The MCP project and its list are already gone. Remove the two remaining lists and the script. Search also grants individual runfile names and needs the shared name for internal access.
- “Keep only the three files that run in both phases as extra entries.” The props file excludes 56 files. Six dual-phase files need standalone coverage. release-03, generator-19, generator-20 (parameterized constructor), repl-04, routing-37 and operation-endpoint-dispatch each have code guarded by `#if !JARIBU_MULTI` beyond the entry point.

## Results

Test runfiles now share the friend name `TimeWarp.Nuru.Tests`. Nuru, Parsing and Search grant access to that name, and the consumer check keeps its own identity. Removed the generated lists and their script. The standalone runner reads `CiTestExcludes` from the multi-mode props file and adds six files with standalone-only cases. The 62 paths include the previous 61 plus routing-37, so CI also checks rejection of `--Section:Key=value`. The NURU_A003 guidance now points to `CiTestExcludes`.

Review disposition: clean after 2 rounds (roster: general; effort 3, then 1). Final counts: 0 open, 3 fixed (M1 bug, M2 suggestion, M3 nit), 0 wontfix. Records are in `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

- Smoke — Run `./bin/dev build` and the five test files below in one `./bin/dev test` invocation. Compare the normalized props includes plus the runner extras against the previous runner paths.
- Expect — White-box tests can access internals, consumer compilations have no grant, and all 62 standalone files appear once.
- `./bin/dev build` passed.
- `tests/timewarp-nuru-tests/lexer/lexer-01-basic-token-types.cs` passed 21 tests.
- `tests/timewarp-nuru-search-tests/search-01-fts-sanitizer.cs` passed 27 tests.
- `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- `dotnet build tests/ci-standalone/run-standalone-tests.cs -v q` passed. The driver has no `#if !JARIBU_MULTI` guard. This compiled it without launching the suite.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs` passed all 19 standalone tests.
- A Python XML and path comparison verified 56 exclusions plus six extras, all distinct and present. Only routing-37 was new compared with the original runner.
- `dotnet msbuild tests/devcli-consumer-check/devcli-consumer-check.csproj -getProperty:AssemblyName` returned `devcli-consumer-check`.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 2 warnings (task store read failed for one live task and 101 unmatched paths).

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
