## Goal (implementer restatement)

- Emit JSON calls that are safe for trimming and AOT.
- RR-package-02: Generated JSON output gives trim and AOT warnings, and this repo hides them from itself.
- Check that each place still looks as described before changing it.
- Emit the Serialize overload that takes a JsonTypeInfo using context.GetTypeInfo(typeof(T)).
- Remove the seven IL codes from the root NoWarn. Fix whatever appears.
- Change only what this card names. Stop before a release.

## Session

Fix pass for M1–M3. Running generator-62 alone reproduced IL2075 and two TWA0023 errors. Typed route interfaces replace property enumeration. The status route checks the generated type name. Generator-68 loads an emitted assembly and needs a JIT host.

The initial multi-mode environment lacked usable devices for Git and shell tests. A retry lost dependencies when the shared runfile cache disappeared. The successful run used a local zsh package, device access, a private runfile cache and an in-process build without shared compiler or MSBuild servers.

Confirmed both Default.Options calls in handler-invoker-emitter.output.cs and the seven IL codes in Directory.Build.props.

Removing the seven codes exposed IL2026 and IL3050 on JsonArray.Add<T>. Passing a JsonNode selects the trim-safe overload and keeps the schema string "null". The standalone Roslyn consumer test loads the SDK generator dynamically, so it runs as a JIT host. Production AOT settings are unchanged. Fixed TWA0023 parameter names in the two affected routing and schema runfiles.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:26:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2b9e4d52-2600-415a-b0d6-9d4f79a785e9, max-turns 80, artifacts verdict.json — 2026-12-27T04:29:04Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:05:53Z

## Results

Generated handlers now use JsonTypeInfo from the user context, then the built-in context, with ToString as the final fallback. Removed all seven root IL suppressions and fixed the nullable schema writer. The consumer compilation test checks the metadata overload and rejects both previous Options calls. The AddLogging test runs its emitted assembly under the JIT, and the multi-app behavior test reads route values through typed interfaces without trim suppressions.

### How to validate

Smoke the build and run the following files together with `./bin/dev test`. Expect the generated consumer to compile, value and anonymous results to render, and nullable typed IDs to retain their schema.

- `./bin/dev build` passed with zero warnings and errors after the schema fix.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed after configuring the dynamic Roslyn host.
- `tests/timewarp-nuru-tests/routing/routing-39-value-type-results.cs` passed after the parameter rename.
- `tests/timewarp-nuru-tests/routing/routing-40-anonymous-type-results.cs` passed.
- `tests/timewarp-nuru-mcphost-tests/mcphost-08-typed-id-schema.cs` passed after the parameter renames.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings were task-live-dead-end (one store read failure) and written-paths (104 unmatched paths).

#### Round 1 fixes

Smoke both generator files together with `./bin/dev test` after clearing the cache. Expect the behavior to see the correct bound values in both apps and all eight logging cases to pass.

- `ganda runfile cache --clear --quiet` ran before the build.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-nuru-tests/generator/generator-62-delegate-behavior-command-classes.cs` passed on its own after replacing an empty marker interface flagged by CA1040.
- `tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs` passed all 8 cases.
- `DOTNET_PROCESSOR_COUNT=4 dotnet run tests/ci-standalone/run-standalone-tests.cs` passed all 57 files.
- `NURU_CI_PHASE=multi dotnet run --no-cache --file tests/ci-tests/run-ci-tests.cs` passed 2,499 tests with 6 skipped and zero failures.
- `./bin/dev self-install` published and installed the AOT dev CLI.
- `cd tests/devcli-consumer-check && dotnet build` passed with zero warnings and errors.
- `ganda repo audit --fix` passed 47 checks with zero failures and 3 notices covering the live task 668 kitchen, one task store read failure and 104 unmatched paths.

### Review disposition

Clean after 2 rounds (effort 1, general reviewer). Final counts: 2 bugs fixed (M1, M2), 1 suggestion fixed (M3), 0 open, 0 wontfix. The rounds are under `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
