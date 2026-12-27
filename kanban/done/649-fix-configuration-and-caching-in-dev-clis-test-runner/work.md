## Session

- Implementer in the claimed task 649 worktree, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:31:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 503b52c1-e105-4726-9889-8c1670735584, max-turns 80, artifacts verdict.json — 2026-12-26T23:35:32Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:41:19Z

## Goal (implementer restatement)

- Fix configuration and caching in DevCli's test runner.
- RR-dev-cli-01: `dev test` can pass against an old copy of the library.
- RR-dev-cli-04: The `test` command is a private copy of one that DevCli ships (deletion).
- In timewarp-nuru, `JaribuDevTestRunner` passes no configuration, so it cannot test a Release build.
- It also does not pass `--no-cache`, so it can reuse an old library build when the reference comes from a `Directory.Build.props`.
- Check `tools/dev-cli/endpoints/test.cs:115-136` and `tests/Directory.Build.props:33` against snapshot 1a1eaf9f3.
- Delete the `ProjectReference` and put `#:project $(RepositoryRoot)source/timewarp-builder/timewarp-builder.csproj` in each test file for dev test, coverage runs and direct runs. The alternative is `WithNoCache()` in test.cs.
- Delete `--filter` (RR-dev-cli-02).
- Change only what this card names. Stop before a release.
- Test the caching problem in a repository that uses the shared runner before changing it. It was measured only in timewarp-builder.

## Spec corrections

- “Delete the ProjectReference at tests/Directory.Build.props:33” and “put #:project ... timewarp-builder.csproj in each test file” describe the Builder checkout. Nuru references its own library and analyzer. Use the card's WithNoCache() alternative in the shared Jaribu runner. Apply it to Nuru’s nested suite and standalone test launches too. Standalone tests use the shared Debug build. Direct SDK runs and third-party suite internals control their own caching and configuration.
- “The test command is a private copy” and “delete --filter (RR-dev-cli-02)” refer to Builder's private endpoint. Nuru has no tools/dev-cli/endpoints/test.cs. Its partial TestCommand adds only phase and coverage. The shared route already rejects --filter for Jaribu and exposes it for custom runners. There is no private option to delete here.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Before changing the runner, used Nuru's installed shared runner with a small runfile that prints Probe.Value and an adjacent library referenced only through the test directory's Directory.Build.props. Ran `./bin/dev test artifacts/probe649/tests/check.cs`, changed only the library from “first” to “second”, and repeated the command. Both runs passed and printed “first” (11.2 s and 2.3 s).
- Reinstalled the CLI with `dotnet run --file tools/dev-cli/dev.cs -- self-install`. Added the assembly configuration to the probe output. With the runfile now held constant, editing only the library changed the result from “second” to “third”. Both runs reported Release (10.5 s and 10.1 s). Bypassing the cache costs time on repeat runs.

## Results

The shared Jaribu runner now checks project references on each invocation, including references supplied by Directory.Build.props. Named files and suite runfiles default to Release to match dev build. Consumers can select another configuration when registering the runner. A regression test covers both Release and an explicit Debug override. Nuru passes `--no-cache` again when starting its standalone suite and each standalone file, so children pick up the latest shared Debug assemblies without rebuilding them in parallel.

### How to validate

- Smoke: Run a file that prints a referenced library value and its assembly configuration through `dev test`. Supply the project reference through Directory.Build.props. Change only the library value and repeat.
- Expect: Both runs report Release and the second prints the new value. Confirmed with the probe above.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs` passed all 13 tests. All six package hashes matched after the run.
- `tests/ci-tests/run-ci-tests.cs` has no `#if !JARIBU_MULTI` guard. Checked the nested suite launch below. CI runs the multi-mode suite.
- `tests/ci-standalone/run-standalone-tests.cs` has no `#if !JARIBU_MULTI` guard. Ran `dotnet run --no-cache --file tests/ci-standalone/run-standalone-tests.cs` using the absolute SDK path and a temporary PATH shim to capture child arguments. Verified five Debug build commands followed by 57 run commands with `--no-cache` and `BuildProjectReferences=false`. CI executes the child tests.
- `ganda repo audit --fix` passed with 47 checks passed, 0 failures and 3 warnings (kanban-landed, task-live-dead-end, written-paths).
- Smoke: Run `rg -U 'DotNet\.Run\(\)[^;]*?\.WithFile' tests/ci-*/run-*.cs` and inspect both launches.
- Expect: Each launch includes `.WithNoCache()` before `.WithFile(...)`. The standalone children keep `BuildProjectReferences=false` after the serial Debug builds.

### Review

- Round 1, effort 1, roster `general`, reviewer-claude, 2026-12-27. Commit 5a0075df5777fbebb4f0e8403e7c028f825f5b5b.
- Open: 1 bug (M1, standalone phase children still reuse stale library builds), 1 suggestion (M2, changelog entry), 1 nit (M3, outdated comment in source/Directory.Build.props). No disposition yet; a fix pass is needed.
- No misread: the Goal restatement matches the task, and the spec corrections hold in this repository.
- Host files: `review/review-framework.md`, `review/round-1/`.
- Fix pass 2 addressed M1 in both nested launches, M2 in the Unreleased changelog and M3 in the Release-only packing comment.
- Round 2, effort 1, roster `general`, reviewer-claude, 2026-12-27. Commit 03915a776e79903d32a34a517b28f272f157ac2d.
- Final counts: 0 open, 3 fixed (M1 bug, M2 suggestion, M3 nit), 0 wontfix. No new findings and no misread.
- Disposition: clean. Host files: `review/round-2/`.
