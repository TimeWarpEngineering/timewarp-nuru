## Goal (implementer restatement)

Emit code that always compiles and is the same in every build
- **RR-emit-04:** Generated source differs from one build process to the next.
- **RR-emit-06:** Constructed: emitted code is patched and named with string replacement, which can produce code that does not compile.
- **RR-extract-08:** Constructed: an options validator that generated code cannot construct is emitted anyway.
- **RR-extract-09:** Constructed: copied source text is made safe to move in one place only.
- **Confirm first:** extract-08. A validator that is not accessible, or that needs constructor arguments, is emitted with `new`.
- Use the index of the alias in its label, and ban `string.GetHashCode` in the analyzer project. This part is small and can go first.
- Prefix emitted locals, use one name sanitizer, and qualify every piece of copied source.
- Require an options validator to be accessible, with an accessible constructor without parameters.
- **Done when** a table test compiles the emitted code for each case.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-extract-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

Confirmed RR-extract-08. FindValidatorForOptionsType accepts private nested validators and validators with only parameterized constructors. Both reach generated construction.

The current emitters still used process-specific hashes, replacement inside conversion and client expressions, and unprefixed bindings. The copied expressions still depended on their original scope. The review's endpoint line numbers have moved. Validator selection happens in HandlerExtractor and construction in ServiceResolverEmitter.

Kept user imports. The search project reproduced CS0433 when two logging assemblies exposed LoggingBuilderExtensions. The qualifier keeps extension syntax for ambiguous containers and qualifies the arguments. Conditional and ref extension calls can also need imports. Repeated typed HTTP registrations share one field and use the first configuration.

The first test location exceeded the 500-line limit. Moved the cases into the existing member and type name compilation harness and restored generator-75 unchanged. The table uses an interface for the generic service so Nuru recognizes it as an injected dependency.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:38:38Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:42:49Z
- Conflict: verify found origin/master (5a7dd7e6d) conflicting in source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T09:38:42Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 44e423e2-c35c-49dc-9132-1cd273d51431, max-turns 120, artifacts verdict.json — 2026-12-27T09:48:47Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:54:11Z

## Results

Use route-local alias indexes and ban string hashes in the analyzer. Separate route and service bindings, constructor dependencies, options temporaries and handler results. Encode service, behavior and framework type names with one helper, emit each typed HTTP field once, and preserve the original client parameter. Generate nullable conversions directly from the conversion map. Filter out validators that generated code cannot construct and qualify copied source in its original semantic context.

### How to validate

Smoke by running the build and the four generator files below together with `./bin/dev test`. Expect generated consumers to compile with indexed labels, colliding route names, nullable characters, closed generic services, shared clients and aliased references. Expect only accessible parameterless validators to be constructed.

- `./bin/dev build` passed with zero warnings and errors after correcting analyzer diagnostics and the ambiguous logging extension call.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-39-keyword-param-identifiers.cs` passed 2 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-44-referenced-type-arguments.cs` passed 2 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs` passed 8 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs` passed 5 tests on the final fixture run.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The output flagged an unavailable live-task store and unmatched written paths, and reported another active walk.

#### Verify fix pass

Merged origin/master at e1c738282 into the task branch. Both handler argument paths now pass prefixed binding locals through RouteArgument so omitted arguments retain their C# defaults.

Smoke with `./bin/dev build` and one `./bin/dev test` invocation with the files below. Expect keyword bindings to compile and omitted arguments to use the same defaults for argv, JSON and behavior commands.

- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-nuru-tests/generator/generator-31-m7-param-mismatch.cs` passed 1 test.
- `tests/timewarp-nuru-tests/generator/generator-39-keyword-param-identifiers.cs` passed 2 tests.
- `tests/timewarp-nuru-tests/generator/generator-62-delegate-behavior-command-classes.cs` passed 2 tests.
- `tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs` passed 5 tests.
- `tests/timewarp-nuru-tests/routing/routing-03-optional-parameters.cs` passed 15 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report mentioned a concurrent walk, a live-task store read failure and 103 unmatched paths.

#### Round 1 fix pass

M1 gives service declarations and both invocation paths matching `__bound_` locals. The handler result is `__result`. Constructor dependencies have their own prefix so a constructor parameter named result remains safe. Options temporaries cannot shadow a service named optionsValue. M2 uses TypeNameSuffix for behavior fields, generated state and generic framework service arguments. M3 updates the design notes for bindings and validator discovery.

Smoke with the commands below. Expect the table to compile services named result, app and configuration, an endpoint constructor parameter named result, a closed generic behavior and distinct logger fields for A.Item and A_Item. NURU_H005 classified the initial NuruApp app fixture as a route parameter, so the final fixture uses a registered IBox service named app.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs` passed all 5 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Two warnings covered a live-task store read failure and 103 unmatched paths.

### Review

Round 1, effort 2, roster `general` (tw-implementation-reviewer, claude-opus-5-6). Reviewed 1511b7bf9. Disposition is pending a fix pass.

- Open: M1 (bug, service parameter locals and `result` are unprefixed, CS0128), M2 (bug, behavior and framework-service names still use their own sanitizers, a closed generic behavior does not compile), M3 (nit, Design regions describe the old names).
- Wontfix, constructed triggers: M4 (two apps with one typed client share the first configuration), M5 (a validator that cannot be constructed is dropped without a diagnostic), M6 (`SetMinimumLevel` with the logging import inside a namespace block does not compile).
- Records: `review/review-framework.md`, `review/round-1/`.

Round 2, effort 2, roster `general` (tw-implementation-reviewer, claude-opus-5-6). Reviewed 524a55e55. Disposition is pending a fix pass.

- Fixed: M1, M2, M3. Still wontfix: M4, M5, M6.
- Open: M7 (bug, `generator-35-m8-idata-service.cs` still asserts the old local names and fails), M8 (nit, `BehaviorDefinition.EffectiveStateTypeName` and `ShortTypeName` have no callers).
- Command run for M7: `dotnet run tests/timewarp-nuru-tests/generator/generator-35-m8-idata-service.cs`, 0 passed and 1 failed.
- Records: `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M7, M8
