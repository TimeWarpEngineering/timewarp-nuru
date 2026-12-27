## Session

- Implementation of task 696 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:24:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 967d7b74-293a-47da-8ae3-a5e0c24b24ce, max-turns 200, artifacts verdict.json — 2026-12-27T12:27:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:30:51Z

## Goal (implementer restatement)

- Filter endpoints once, and merge duplicate emitter code.
- RR-emit-10. Compute each app's endpoints once when the model is built, store them on the app model, and delete the emitter copy.
- Keep the prefix per group type instead of one joined string.
- RR-emit-11. Confirm first, as corrected. Delete the dead items (GetBuiltInConversion, runtimeDIServices, unused appModel parameter, TopologicalSort and its Design sentences).
- Treat an alias as a route with a different literal prefix.
- Share one table writer between the two help emitters.
- Keep one global:: type-name helper.
- Keep the subscriptions to TimeWarp.Nuru in the telemetry emitter. The workflow spans use that name.
- Check each place against the current code, drop unconfirmed parts, change only what this card names and stop before a release.
- M1. Correct the four Design comments about model construction, NURU_H007, route lookup and UseTelemetry().

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- Confirmed the corrected RR-emit-11 against the claim. RouteMatcherEmitter already passes both primary and alias RouteForm instances to EmitMatch. EmitAliasMatch and CheckUpdatesEmitter no longer exist, so those two edits were dropped.
- GetBuiltInConversion had no caller and runtimeDIServices had no reader. TopologicalSort only ordered declarations, resolvers and resets. Services still construct on first read, dispose in tracked order and undergo cycle detection.
- The telemetry fields only supplied names. Literal AddSource and AddMeter calls keep the TimeWarp.Nuru workflow subscriptions alongside TimeWarp.Nuru.Behavior.
- The five identical type-name helpers now share CSharpIdentifierUtils.WithoutGlobalPrefix. HandlerExtractor's keyword mapping has different semantics and stays separate.
- A pre-existing TWA0023 in the REPL service scope fixture prevented its standalone run. Renamed the AddRepl lambda parameter to replOptions to exercise the scope changes.

## Results

Each app now stores its validated fluent routes followed by its selected endpoints. Dispatch, help, capabilities, completion and REPL use that same order. Filtering removes whole group prefixes even when a group spans several words or a base class contributes none. Root and command help share parameter and option tables, with built-in rows confined to root help. The generator also shares type-name normalization, drops unused service ordering and conversion code, and subscribes directly to the workflow telemetry names.

### How to validate

- Smoke — Run `./bin/dev build`, then `./bin/dev test` with the files below in one call, then `ganda repo audit --fix`.
- Expect — Filtered apps dispatch the remaining group words, unfiltered apps keep the full path, and aliases and help retain their spelling. REPL services keep their lifetimes and telemetry includes both Nuru names.
- `./bin/dev build` passed after correcting TWA0023 names and moving a design comment for TWA0053.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-19-group-filtering.cs` — 8 passed.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-43-telemetry-options.cs` — 11 passed.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-51-repl-service-scopes.cs` — 6 passed on rerun after fixing TWA0023.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-78-member-and-type-names.cs` — 5 passed.
- `./bin/dev test tests/timewarp-nuru-tests/help/help-01-per-route-help.cs` — 11 passed.
- `./bin/dev test tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs` — 7 passed.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-29-multiword-group-alias.cs` — 4 passed.
- `ganda repo audit --fix` passed with 48 checks, zero failures and two warnings. The task store read failed for one live task and written-paths reported 101 unmatched paths.

#### Round 1 fix

- Corrected the four Design comments in M1. No runtime or generator behavior changed.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-19-group-filtering.cs` passed all 8 tests. The unprefixed base above a root group described in M2 remains untested.
- `ganda repo audit --fix` passed 48 checks with zero failures. One live task could not be read and written-paths reported 101 unmatched paths.

### Review disposition

- Outcome: accepted-exceptions after 2 rounds, roster `general` (effort 3 in round 1, effort 1 in round 2). Zero findings are open.
- M1 (suggestion) fixed: the four Design comments match the code.
- M2 (nit) wontfix: a filtered root group that inherits from a base class with no prefix keeps its own prefix. The trigger is constructed. No filtered root group in the org's master worktrees has a base class.
- M3 (nit) wontfix: inline `global::` strips remain outside the five copies that RR-emit-11 names.
- Records: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
