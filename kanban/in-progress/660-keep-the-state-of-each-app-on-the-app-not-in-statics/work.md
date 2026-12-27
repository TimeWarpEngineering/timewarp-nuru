## Goal (implementer restatement)

- Keep the state of each app on the app, not in statics.
- Depends on 727. The session and command lifetimes are removed.
- RR-emit-02: State that belongs to one app lives in process statics, and a new app resets only part of it.
- RR-emit-13: Evidence gap: no rule says who disposes singletons.
- Move the service provider, behaviors and logger factory from process statics to an object on the `NuruApp`.
- Write the rule for who disposes singletons in the services Design region (emit-13), and make that object the owner.
- Done when two runtime DI apps with different terminals, built in one process, each use their own.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Task 660, implementer pass after task 727.

Confirmed the runtime root, AddLogging factory and behavior caches were static after 727. The old app comparison reset source-generated services and only logging-dependent behaviors. Each call now selects its own app's state. The app owner calls DisposeAsync after the final call. The source-gen mediator bridge borrows its service graph, so disposing it independently would release borrowed objects twice.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:21:42Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 7b44d8d3-a331-4de2-92f8-3f73286ecf9a, max-turns 120, artifacts verdict.json — 2026-12-27T18:26:07Z

## Results

Keep runtime DI roots, generated singletons, behaviors and AddLogging factories on each NuruApp. Disposing an app releases its runtime root and generated disposables in reverse creation order. Regression tests alternate two apps built at one site and check terminal output, singleton identity, disposal and logger isolation.

### How to validate

Smoke — Build two apps at the same site with separate TestTerminals. Run A and B, dispose B twice, then run A again and dispose it.

Expect — Each terminal starts at one. A advances to two, B releases its writer and behavior once, and each app reuses only its own logger factory.

- `./bin/dev build` passed with zero warnings and errors after fixing analyzer diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-15b-runtime-di-lifetimes.cs` passed 4 tests after correcting fixture binding and analyzer diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-70-per-app-logger-factory.cs` passed 2 tests after correcting fixture names.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-51-repl-service-scopes.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-35-call-context.cs` passed 7 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings concerning another live kitchen, a task store read and unmatched paths.

The four files ran serially in one dev test invocation. Only the first two needed a second invocation.

### Review

- Round 1 (effort 2, roster general, commit e819cd037): not yet disposed. Open: M1 (bug), M2 (suggestion). No fixed or wontfix findings.
- Findings are under `review/round-1/`.

## Learnings

- Misread, found in review round 1: the goal restatement keeps only the headline of RR-emit-02. Its evidence in task 643 lists three pieces of state, and the third is the telemetry logger factory going stale on a second `RunAsync` of the same app. The card's fix text also names refreshing the logger factory. That case still fails (M1).

## Review

- Round 1: Blocked — open M1, M2
