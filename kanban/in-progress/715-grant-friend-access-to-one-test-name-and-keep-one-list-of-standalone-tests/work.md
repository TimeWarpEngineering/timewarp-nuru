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

## Spec corrections

- “Delete the script and the three files.” The MCP project and its list are already gone. Remove the two remaining lists and the script. Search also grants individual runfile names and needs the shared name for internal access.
- “Keep only the three files that run in both phases as extra entries.” The current runner has 61 paths and the props file excludes 56. Preserve all five dual-phase files. release-03, generator-19, generator-20 (parameterized constructor), repl-04 and operation-endpoint-dispatch each have code guarded by `#if !JARIBU_MULTI` beyond the entry point.

## Results

Test runfiles now share the friend name `TimeWarp.Nuru.Tests`. Nuru, Parsing and Search grant access to that name, and the consumer check keeps its own identity. Removed the generated lists and their script. The standalone runner reads `CiTestExcludes` from the multi-mode props file and adds the five files with standalone-only cases, preserving all 61 paths.

### How to validate

- Smoke — Run `./bin/dev build` and the four files below in one `./bin/dev test` invocation. Compare the normalized props includes plus the runner extras against the previous runner paths.
- Expect — White-box tests can access internals, consumer compilations have no grant, and every standalone file appears once.
- `./bin/dev build` passed.
- `tests/timewarp-nuru-tests/lexer/lexer-01-basic-token-types.cs` passed 21 tests.
- `tests/timewarp-nuru-search-tests/search-01-fts-sanitizer.cs` passed 27 tests.
- `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI driver with no `#if !JARIBU_MULTI` guard. CI runs it. A Python XML and path comparison matched 61 distinct existing paths against the pre-change runner.
- `dotnet msbuild tests/devcli-consumer-check/devcli-consumer-check.csproj -getProperty:AssemblyName` returned `devcli-consumer-check`.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (another live task, task store read and unmatched paths).

## Review

- Round 1: Blocked — open M1, M2, M3
