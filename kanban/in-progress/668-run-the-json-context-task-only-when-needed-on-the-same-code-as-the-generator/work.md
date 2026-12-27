## Goal (implementer restatement)

- Run the JSON context task only when needed, on the same code as the generator
- **RR-package-01:** The JSON context task runs on every build and makes the compiler run again.
- **RR-package-06:** Constructed: the JSON task and the generator do not look at the same code.
- Write the file only when it differs, and give the target inputs and outputs.
- Find apps through the generator's own search. Pass the project constants and language version. Let unexpected errors fail the build.
- **Done when** a second build of a sample skips the compiler, and a route result with no JSON registration gives a diagnostic.
- **Fix:** write the file only when its content differs. Give the target `Inputs` (sources, references, project files) and an `Outputs` stamp file, and add the `Compile` item in a separate target that always runs. Add the file to `FileWrites`.
- **Fix:** let the task find apps through the same `Build()` search as the generator. Pass `DefineConstants` and `LangVersion` to it. Let unexpected exceptions fail the build, which answers Q1.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

- Round 1 M1. Include an existing context during design-time builds without generating it or reporting NURU_H010.
- Round 1 M2. Run the CI test assembly and verify-samples after clearing the runfile cache.
- Round 1 M3. Document NURU_H010, incremental builds and extraction failures in Unreleased.
- Round 2 M4. Keep CoreCompile up to date across a regular build, a design-time build and a second regular build of one SDK project.

## Session

- Implementation by Codex under ganda task work 668 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:43:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6d591619-e84c-4651-a3f2-8297e38d858a, max-turns 120, artifacts verdict.json — 2026-12-27T04:48:37Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:05:14Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:14:21Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
## Notes

Confirmed the unconditional write, missing target inputs and outputs, default parse options, separate method scan and swallowed extraction exceptions in the claim. The shared BuildLocator and AppExtractor now drive discovery. The task and diagnostic use the invoker's JSON output strategy. NURU_H010 is a warning so projects can see which route is missing a registration while retaining the existing runtime fallback.

Round 2 M4. The targets now append NURU_DESIGN_TIME_BUILD to the design-time compiler arguments immediately before CoreCompile. The generator reads the symbol from Roslyn parse options. This keeps the shared SDK editorconfig stable and avoids adding a NoWarn suppression.

## Results

The JSON context task now skips unchanged builds, preserves identical output, and removes the generated file when the last JSON route disappears. It uses the generator's Build() search with the project's conditional symbols and language version. Unexpected extraction failures fail the build. The generator reports NURU_H010 on a route whose JSON result lacks a registration, even when other results are registered. Design-time builds reuse an existing context and defer this warning until a regular build can verify the registrations.

### Review

- Round 1 (effort 2, axis general, reviewed 3ef7ca791): 1 bug, 1 suggestion and 1 nit, all open. Outcome: fix pass needed for M1, M2 and M3. The fix pass addressed M1 with design-time handling and regression tests, M2 with the multi-file assembly and samples, and M3 with Unreleased entries. Findings are under `review/round-1/`.
- Round 2 (effort 2, axis general, reviewed 07221bd32): M1, M2 and M3 are fixed. One new bug, M4, is open: the `DesignTimeBuild` compiler-visible property makes the first regular build after each design-time build run the compiler again. Outcome: fix pass needed for M4. Findings are under `review/round-2/`.
- Round 3 (effort 2, axis general, reviewed 56314c451): M4 is fixed and there are no new findings. Final count: 2 bugs, 1 suggestion and 1 nit, all fixed, 0 open. Disposition: clean. Findings are under `review/round-3/`.

### How to validate

- `./bin/dev build` passed in Release on the M4 fix pass.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs` passed all seven tests after correcting two local names and using AppContext.BaseDirectory for the task assembly directory. Coverage includes conditional expression-bodied builds, timestamp preservation, stale output deletion, partial registration and referenced endpoints. The design-time checks expect an existing context in Compile, no generation side effects and no NURU_H010 for missing registrations.
- Smoke by running the generator-60 SDK regression with a regular Build, a design-time Compile with SkipCompilerExecution and ProvideCommandLineArgs, and another regular Build sharing the same obj directory.
- Expect the intermediate assembly timestamp to stay unchanged. This passed on SDK 11.0.101.
- Smoke with a temporary SDK executable under samples referencing timewarp-nuru. Define ROUTES, put a default route returning new Item("a", 1) under #if ROUTES in a constructor, assign the built app to a field and call RunAsync on that field. Run `dotnet run --project samples/smoke668 -c Release -v normal` twice. Replace the result with a string and repeat.
- Expect JSON `{"name":"a","count":1}` both times, then plain text and no generated context after the change. Both second runs reported GenerateNuruJsonContext and CoreCompile skipped as up to date. Removed the temporary sample.
- Cleared 101 entries with `ganda runfile cache --clear` before validation.
- `NURU_CI_PHASE=multi dotnet run --file tests/ci-tests/run-ci-tests.cs` compiled with JARIBU_MULTI and ran 2,505 cases. 2,496 passed, six skipped and three failed because zsh was absent. Reran the same compiled assembly with `NURU_CI_PHASE=multi JARIBU_FILTER_TAG=Completion` in bubblewrap with checksum-verified Arch zsh 5.9.2. All 94 selected cases passed, including the three failures.
- `./bin/dev verify-samples` built all 68 samples successfully.
- `ganda repo audit --fix` passed 48 checks with zero failures on the M4 fix pass. Two warnings remain about a task store read failure and 104 unmatched paths.
