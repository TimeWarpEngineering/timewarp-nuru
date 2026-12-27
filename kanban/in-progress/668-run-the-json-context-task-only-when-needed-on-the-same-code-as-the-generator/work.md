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

## Session

- Implementation by Codex under ganda task work 668 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:43:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6d591619-e84c-4651-a3f2-8297e38d858a, max-turns 120, artifacts verdict.json — 2026-12-27T04:48:37Z

## Review

- Round 1: Blocked — open M1, M2, M3

## Notes

Confirmed the unconditional write, missing target inputs and outputs, default parse options, separate method scan and swallowed extraction exceptions in the claim. The shared BuildLocator and AppExtractor now drive discovery. The task and diagnostic use the invoker's JSON output strategy. NURU_H010 is a warning so projects can see which route is missing a registration while retaining the existing runtime fallback.

## Results

The JSON context task now skips unchanged builds, preserves identical output, and removes the generated file when the last JSON route disappears. It uses the generator's Build() search with the project's conditional symbols and language version. Unexpected extraction failures fail the build. The generator reports NURU_H010 on a route whose JSON result lacks a registration, even when other results are registered.

### Review

- Round 1 (effort 2, axis general, reviewed 3ef7ca791): 1 bug, 1 suggestion and 1 nit, all open. Outcome: fix pass needed for M1, M2 and M3. No disposition yet. Findings are under `review/round-1/`.

### How to validate

- `./bin/dev build` passed in Release after correcting analyzer naming and collection initialization diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs` passed all five tests after correcting constant naming and diagnostic formatting. Coverage includes conditional expression-bodied builds, timestamp preservation, stale output deletion, partial registration and referenced endpoints.
- Smoke with a temporary SDK executable under samples referencing timewarp-nuru. Define ROUTES, put a default route returning new Item("a", 1) under #if ROUTES in a constructor, assign the built app to a field and call RunAsync on that field. Run `dotnet run --project samples/smoke668 -c Release -v normal` twice. Replace the result with a string and repeat.
- Expect JSON `{"name":"a","count":1}` both times, then plain text and no generated context after the change. Both second runs reported GenerateNuruJsonContext and CoreCompile skipped as up to date. Removed the temporary sample.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering the live task 667, a task store read failure and 104 unmatched written paths.
