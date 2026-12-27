## Goal (implementer restatement)

- Keep the state of each app on the app, not in statics.
- Depends on 727. The session and command lifetimes are removed.
- RR-emit-02: State that belongs to one app lives in process statics, and a new app resets only part of it.
- Refresh the logger factory on every run.
- M1. Run one telemetry app twice and check that both the cached service and the service first resolved in run two log in run two.
- M2. Document one singleton per app, caller disposal after the last call and what that releases, and add an Unreleased entry.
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

Fix pass 2 addressed M1 and M2. The initialization guard runs once per app, while each telemetry flush disposes the run's target. Cached loggers now resolve their category against the current target on every use. The configuration page and changelog explain caller disposal.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:31:50Z

## Results

Keep runtime DI roots, generated singletons, behaviors and AddLogging factories on each NuruApp. Disposing an app releases its runtime root and generated disposables in reverse creation order. Regression tests alternate two apps built at one site and check terminal output, singleton identity, disposal and logger isolation. Cached and newly resolved services both export logs through the current telemetry factory on repeated runs. The configuration guide shows how to dispose the app after its final call.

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

#### Fix pass 2

Smoke — Run one telemetry app twice with a different local OTLP collector on each run. Resolve a singleton with a typed logger on the first run and another taking ILoggerFactory on the second.

Expect — Both runs exit zero. The first collector receives the early message and the second receives both messages.

- `./bin/dev build` passed with zero warnings and errors after correcting TWA0053 and TWA0023.
- `./bin/dev test tests/timewarp-nuru-tests/telemetry/telemetry-04-otlp-endpoint-paths.cs` passed 10 tests after switching the fixture to interface injection and correcting IDE2003.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` passed 11 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-69-endpoint-constructor-logger-warning.cs` passed 7 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings about another live kitchen, a task store read and unmatched paths.

The three files ran in one invocation. Only the telemetry file needed a rerun.

### Review

- Round 1 (effort 2, roster general, commit e819cd037): raised M1 (bug) and M2 (suggestion).
- Round 2 (effort 2, roster general, commit 4fec0656d): M1 and M2 are fixed. No new findings.
- Final counts: 1 bug fixed, 1 suggestion fixed, 0 open, 0 wontfix.
- Disposition: clean.
- Findings are under `review/round-1/` and `review/round-2/`.

## Learnings

- Misread, found in review round 1: the goal restatement keeps only the headline of RR-emit-02. Its evidence in task 643 lists three pieces of state, and the third is the telemetry logger factory going stale on a second `RunAsync` of the same app. The card's fix text also names refreshing the logger factory. Fix pass 2 added that line to the restatement and fixed the case (M1).

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
