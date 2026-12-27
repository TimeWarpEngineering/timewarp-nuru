## Session

- Implementation of task 703 after task 686.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:58:13Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3224f5ff-53e7-48cd-ae50-8bada7043390, max-turns 200, artifacts verdict.json — 2026-12-27T12:01:57Z

## Goal (implementer restatement)

Write each builder method once.

- RR-core-08. Make NuruAppBuilder sealed and non-virtual, delete the non-generic EndpointBuilder, and use one endpoint builder with the parent type as its parameter for both cases.
- RR-gen-model-09. Use one sealed, non-generic IrAppBuilder, with void methods.
- IrRouteBuilder and IrGroupBuilder take their parent as a common base type that has Map, WithGroupPrefix and the register action.
- Delete ir-builders/abstractions/.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

Both findings still applied after 686. Sealing the runtime builder also required concrete receivers for completion, updates, MCP and daemon extensions. App-only Map and Build now extend EndpointBuilder<NuruAppBuilder>. The Build interceptor takes its receiver from Roslyn's method symbol. The interpreter passes the existing parse result to the shared route source.

## Results

Sealed NuruAppBuilder and replaced the separate app and group endpoint implementations with one builder typed by its parent. The interpreter now calls a single sealed IrAppBuilder with void configuration methods. Apps and groups share route creation, prefix accumulation and registration through IrRouteSource. Removed the forwarding interfaces and added coverage for an alias on a nested route.

### How to validate

Smoke with the build and the three files below in one dev test invocation. Expect the interpreter to bind all builder overloads, retain the alias on `one two child`, register an open route once at Build and preserve nested prefixes.

- `./bin/dev build` passed with zero warnings and errors after fixing type-stem names, unused stub arguments and endpoint forwarding.
- `./bin/dev test` ran the following files serially in one call.
  - `tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed 4/4.
  - `tests/timewarp-nuru-tests/builder/builder-02-endpoint-builder-build.cs` passed 3/3.
  - `tests/timewarp-nuru-tests/routing/routing-27-nested-route-groups.cs` passed 4/4.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report mentions other live walks, a live task store read failure and unmatched paths.
