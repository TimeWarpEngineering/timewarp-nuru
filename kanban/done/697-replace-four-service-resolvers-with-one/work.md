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

Round 1 fix M2 distinguishes an unsupported registration from a missing dependency. M1 remains marked wontfix in the review.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T19:36:39Z

CI fix for PR #556, run 52161026121. The single-type AddHttpClient registration must resolve Gen75Http in the consumer endpoint handler.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T19:54:11Z

## Results

Delegates, endpoint handlers, behaviors and registered service constructors now share one resolver with the validator. It defers expression generation until cycle checks pass. Typed HTTP clients now reach behavior and service constructors. For AddHttpClient<TClient>, the generator uses TClient as both service and implementation. Missing required dependencies produce NURU050 or NURU051, while optional parameters and renderers keep their fallbacks without inspecting generated text. Factory, instance and inaccessible registrations retain their own diagnostics without extra missing-service errors.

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

#### Round 1 fix M2

- Smoke by running the files below together. Generator-42 injects the same service into a handler and a service constructor.
- Expect NURU053 for a factory or instance and NURU054 for a private implementation, with no NURU050, NURU051 or generated source.
- `./bin/dev build` passed with zero warnings and errors after moving the design comment into its region.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-20-issue184-repro.cs` passed 1 test.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-20-parameterized-service-constructor.cs` passed 5 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-42-extension-method-lowering-diagnostics.cs` passed 10 tests including all three registration variants.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` passed 14 tests after moving the new cases to the existing generator-42 fixture to respect the file limit and using equality checks in the assertion expression tree.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-82-registration-extraction.cs` passed 4 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task store entry and 32 unmatched paths.

#### CI fix for PR #556

- Smoke by compiling the generator-75 consumer with AddHttpClient<Gen75Http> and an endpoint that requires Gen75Http.
- Expect the handler to compile without NURU050 and the generated source to construct Gen75Http with the configured HTTP client.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed all 6 tests, including the endpoint case from run 52161026121.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task store entry and 32 unmatched paths.

### Review disposition

- Three rounds with the general reviewer. Disposition is accepted-exceptions with 0 open findings.
- Round 3 reviewed the CI fix in 84e52801d. The red run 52161026121 had one failing test, generator-75, and the fix addresses its cause.
- M3 (nit) is wontfix because its trigger is constructed. `AddHttpClient<IFoo>()` with an interface or abstract class now makes the generator write `new IFoo(...)`, a compile error in generated code, where the first commit on this branch reported NURU050. No org repo registers a client that way.
- M2 (bug) is fixed. Unsupported registrations report only NURU053 or NURU054.
- M1 (nit) is wontfix because its trigger is constructed. One class registered under two interfaces, where another service's constructor takes the second interface, still passes validation and then makes the generator throw (CS8785). Round 1 found no org app with this setup.
- The record is in `review/review-framework.md`, `review/round-1/`, `review/round-2/` and `review/round-3/`.

## Review

- Round 1: Blocked — open M2
- Round 2: Done
- Round 3: Done
