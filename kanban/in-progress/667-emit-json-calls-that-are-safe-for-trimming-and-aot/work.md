## Goal (implementer restatement)

- Emit JSON calls that are safe for trimming and AOT.
- RR-package-02: Generated JSON output gives trim and AOT warnings, and this repo hides them from itself.
- Check that each place still looks as described before changing it.
- Emit the Serialize overload that takes a JsonTypeInfo using context.GetTypeInfo(typeof(T)).
- Remove the seven IL codes from the root NoWarn. Fix whatever appears.
- Change only what this card names. Stop before a release.

## Session

Confirmed both Default.Options calls in handler-invoker-emitter.output.cs and the seven IL codes in Directory.Build.props.

Removing the seven codes exposed IL2026 and IL3050 on JsonArray.Add<T>. Passing a JsonNode selects the trim-safe overload and keeps the schema string "null". The standalone Roslyn consumer test loads the SDK generator dynamically, so it runs as a JIT host. Production AOT settings are unchanged. Fixed TWA0023 parameter names in the two affected routing and schema runfiles.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:26:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2b9e4d52-2600-415a-b0d6-9d4f79a785e9, max-turns 80, artifacts verdict.json — 2026-12-27T04:29:04Z

## Results

Generated handlers now use JsonTypeInfo from the user context, then the built-in context, with ToString as the final fallback. Removed all seven root IL suppressions and fixed the nullable schema writer. The consumer compilation test checks the metadata overload and rejects both previous Options calls.

### How to validate

Smoke the build and run the following files together with `./bin/dev test`. Expect the generated consumer to compile, value and anonymous results to render, and nullable typed IDs to retain their schema.

- `./bin/dev build` passed with zero warnings and errors after the schema fix.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed after configuring the dynamic Roslyn host.
- `tests/timewarp-nuru-tests/routing/routing-39-value-type-results.cs` passed after the parameter rename.
- `tests/timewarp-nuru-tests/routing/routing-40-anonymous-type-results.cs` passed.
- `tests/timewarp-nuru-mcphost-tests/mcphost-08-typed-id-schema.cs` passed after the parameter renames.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings were task-live-dead-end (one store read failure) and written-paths (104 unmatched paths).

## Review

- Round 1: Blocked — open M1, M2, M3
