## Goal (implementer restatement)

- Stop using TimeWarp.Builder
- Search again for code that uses `IBuilder<>` or `INestedBuilder<>` as a type: a parameter, a field, a constraint, a cast or a pattern. If there is one, stop and write it in `work.md` before going on.
- Remove the interfaces from the builder declarations. Keep every `Build()` and `Done()` method and what it returns.
- Remove the package reference, its version, the global `using` and every sentence that names the package.
- Build and run the tests and the samples.
- Add no replacement interface of our own.
- Do not cut a release here.

## Session

- Implementation on task 650 in the claimed worktree (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:33:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8c1ea0a9-d1a6-43be-93bd-b729e2cd54d5, max-turns 80, artifacts verdict.json — 2026-12-26T23:35:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:44:47Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- The tracked C# sources contain six interface declarations on concrete builders and no parameter, field, constraint, cast or pattern consuming either generic interface. The presentation uses an unrelated non-generic name.
- The generated Nuru package manifest has no direct dependency on the retired package. Restore still resolves version 2.1.0-beta.3 through TimeWarp.Ramani 1.0.0-beta.36 and TimeWarp.Terminal 2.0.0-beta.10.
- The standalone REPL test initially failed TWA0023 and RCS1021. Renamed four lambda parameters and used expression bodies for the three single assignments. Assertions are unchanged.

## Results

Removed Nuru's direct dependency on TimeWarp.Builder and the unused interfaces from six route and key-binding builders. All Build() and Done() methods retain their implementations and return types. Updated the archived release notes and fixed analyzer errors in the custom key-binding tests.

### How to validate

- `./bin/dev build` passed for eight projects with zero warnings and errors.
- Ran the three files below in a single `./bin/dev test <files>` invocation, then reran the REPL file alone after the analyzer fixes.
  - `tests/timewarp-nuru-tests/builder/builder-02-endpoint-builder-build.cs` passed 3/3.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-03-groups.cs` passed 7/7.
  - `tests/timewarp-nuru-tests/repl/repl-24-custom-key-bindings.cs` passed 26/26 on rerun.
- Smoke with `dotnet run --file samples/fluent/01-hello-world/fluent-hello-world-lambda.cs`. Expect `Hello World`. Passed.
- Smoke with `dotnet run --file samples/fluent/02-calculator/fluent-calculator-delegate.cs -- add 2 3`. Expect `2 + 3 = 5`. Passed.
- `./bin/dev verify-samples` compiled all 68 samples.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one live task whose store could not be read and 104 unmatched paths. Rechecked the build and all three test files together after the package updates. All passed.

- Fix pass M1: `./bin/dev build` passed all eight projects with zero warnings and errors.
- Smoke with `kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh` against TimeWarp.Nuru 4.0.0-beta.31. Expect `8 PASS` and `0 FAIL`. Observed both counts on 2026-12-27. All regenerated files in `capture/` were byte-identical.
- `ganda repo audit --fix` passed 48 checks with zero failures and the same two warnings as the initial pass.

### Review

- Round 1 (effort 1, general, reviewed 203fef297): one open bug, M1. The `TimeWarp.Nuru` pin moved to 4.0.0-beta.31 without the task 570 proof recapture its comment requires. The fix pass recaptured the proof and updated its version notes.
- Round 2 (effort 1, general, reviewed 8f1eb0685): M1 fixed, no new findings. Final counts: 1 bug fixed, 0 open, 0 wontfix.
- Disposition: `clean`. Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (written by the host).
