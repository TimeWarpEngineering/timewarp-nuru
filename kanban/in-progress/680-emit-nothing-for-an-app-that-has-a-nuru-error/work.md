## Goal (implementer restatement)

Emit nothing for an app that has a Nuru error
- **RR-emit-07:** Constructed: a cycle of transient services recurses without end inside the generator.
- **RR-x-04:** Constructed: NURU055 promises that runtime DI handles a cycle, and nothing here does.
- **Confirm first:** x-04. NURU055 says that runtime DI "handles cycles via lazy resolution", and nothing here does that.
- Stop emitting an app that has a Nuru error. Today a cycle of transient services makes the generator recurse without end.
- Delete the sentence. The validation that runtime DI skips is the Design and stays.
- Give `Should_resolve_circular_dependency_with_runtime_di` a real cycle. Today it has none.
- **Where:** `emitters/service-scope-expressions.cs:65`; `emitters/service-resolver-emitter.cs:315-361`; `nuru-generator.cs` (emission stage)
- **Fix:** do not emit an app whose services have a detected cycle.
- **Where:** `an/diagnostics/diagnostic-descriptors.service.cs:61-68`; `an/validation/service-validator.cs:35`.
- **Fix:** delete that sentence. The skipped validation is the Design and stays. What the Microsoft container does with a cycle was not run.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-x-04. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Implementation by Codex for task 680 on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:36:24Z

## Notes

- Confirmed RR-emit-07. Construct calls ResolveConstructorArguments, which re-enters Construct for transient dependencies. The model previously included apps even after validation reported a cycle.
- Confirmed RR-x-04. The emitter builds the Microsoft provider and calls GetRequiredService. ServiceValidator skips runtime DI by design. The old test registered unrelated services. The real cycle now produces a nonzero exit and a circular dependency error naming both interfaces.
- The standalone constructor runfile required existing field and lambda parameter renames for IDE1006 and TWA0023. The generator tests use interface parameters so Nuru recognizes the service injection.
- The first build attempts caught TWA0053 and IDE0011. Moved the explanation to Design and added braces. Retried only failing test files after fixing naming and the runtime error assertion.

## Results

The generator reports extraction and validation errors but excludes affected apps before expanding transient constructors. A cyclic app now reports NURU055 without suppressing valid sibling apps. NURU055 recommends breaking the cycle. Runtime DI still skips compile-time service validation, and the runtime test verifies that Microsoft DI rejects a real cycle.

### How to validate

Smoke with `./bin/dev build` (passed), then run the following files together with `./bin/dev test`. Expect NURU055 and only the healthy app in mixed output, no source for an invalid standalone app, and a runtime error naming both cyclic services.

- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-26-constructor-dependency-resolution.cs` passed 6/6.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs` passed 5/5.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-58-nuru056-per-run-scoped.cs` passed 4/4.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs` passed 6/6.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report notes another live task, a task store read failure and unmatched written paths.
