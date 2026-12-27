## Goal (implementer restatement)

- Replace four service resolvers with one (RR-emit-09).
- One resolver takes the type, the lifetime it is needed for and the app's DI mode.
- It returns a closed result, an expression or "not registered".
- Report the second as a diagnostic. The validator asks the same resolver.
- Delete the other three methods and the string test.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Implement task 697 in the claimed worktree after 661.

Verified the four paths and renderer string check against the current tree. Task 661 already selects the app root for behaviors. The constructor and behavior paths still missed typed HTTP clients. The validator accepted them from a separate set of names.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T19:28:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8bf2eedb-001f-4f56-957c-a1396393ea73, max-turns 120, artifacts verdict.json — 2026-12-27T19:31:46Z

## Results

Delegates, endpoint handlers, behaviors and registered service constructors now share one resolver with the validator. It defers expression generation until cycle checks pass. Typed HTTP clients now reach behavior and service constructors. Missing required dependencies produce NURU050 or NURU051, while optional parameters and renderers keep their fallbacks without inspecting generated text.

### How to validate

- Smoke by running the five files below together with `./bin/dev test`. The new generator-67 case compiles the same app with and without its typed client registration.
- Expect both constructors to receive a new client and the optional retry count to default to 3. Removing the registration must yield NURU050 and NURU051 and no generated source.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer naming and formatting issues.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` passed 14 tests after correcting fixture formatting and using an interface for service injection.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-15b-runtime-di-lifetimes.cs` passed 4 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-51-repl-service-scopes.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-56-problem-renderer.cs` passed 9 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-69-endpoint-constructor-logger-warning.cs` passed 7 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task store entry and 32 unmatched written paths.

## Review

- Round 1: Blocked — open M2
