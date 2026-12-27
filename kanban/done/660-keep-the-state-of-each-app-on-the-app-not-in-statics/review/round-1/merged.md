# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5b2c2dbcd0d6295859e3f21a452a27fc8aaa1653..e819cd0375e8108cd65ec5901a271c8ab0e77ded
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:266

Violation. The telemetry logger factory held in the per-app state goes stale after the first run, so the third part of RR-emit-02 is not fixed. EnsureServicesInitializedLocked returns early when __fw_NuruApp == app, before it assigns __nuruLoggerFactory. With UseTelemetry(), each RunAsync creates a new app.LoggerFactory, and FlushTelemetryAsync disposes it and sets it to null when the run ends. Trigger: one app with UseTelemetry() and an OTLP endpoint calls RunAsync twice, and the second run first resolves a service that takes ILoggerFactory. Impact: the second run exits 1. Services, __fw_ILogger_* fields and behaviors built in the first run also keep loggers from the disposed factory. The nuru-app.cs Design region says cached services live across repeated calls, which does not hold here. Confirmed with one targeted command, `dotnet run probe.cs` on a temporary runfile outside the repository, run to check this one suspected bug: first=0, second=1, stderr "Cannot access a disposed object. Object name: 'LoggerFactory'." The failure predates this change. Task 643 labelled the trigger constructed, and I found no org app that does this. It stays a bug because this card orders RR-emit-02 fixed, names refreshing the logger factory on every run in its fix text, and ticks the item as done. Fix: make the state follow the current telemetry factory on every call. When the incoming factory differs from the stored one, update __nuruLoggerFactory and make the logger fields and already built services and behaviors log through the live factory, for example through a per-app forwarding ILoggerFactory. Alternatively, keep one telemetry factory for the app's lifetime and dispose it in DisposeAsync, provided the run still exports buffered logs before a CLI exits. Recurrence: a test that runs one telemetry app twice, with one logger-taking service first resolved in run one and another first resolved in run two, and checks that both log in run two.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/configuration.md:164

Opportunity, documentation drift. The new ownership rule is written only in Design regions. NuruApp is now a public IAsyncDisposable, and singletons, single-run scoped services, behaviors and AddLogging factories are released only when the caller disposes the app. The user page says AddSingleton gives "One instance for the process" in the REPL, and line 168 says IDisposable and IAsyncDisposable instances "are disposed at the end of that lifetime". Singletons are now one per app, and nothing disposes them unless the caller does. Trigger: a user follows this page, registers a disposable singleton, and ends with `return await app.RunAsync(args);`. Impact: the singleton is never disposed, although the page says it is. The changelog Unreleased section also has no entry for the new IAsyncDisposable contract or for per-app instances. Fix: change the table to one instance per app, state that the caller disposes NuruApp after its last call (`await using NuruApp app = ...`) and what that releases, and add a changelog entry under Unreleased. Recurrence: none proposed; this is prose that follows a public API change.

## Reviewer summary

I reviewed task 660 at e819cd037. The core change is sound: runtime DI roots, generated singletons, behaviors and AddLogging factories now live on a per-NuruApp state object, and that object disposes them once, in reverse creation order. The card's "Done when" case (two runtime DI apps with different terminals from one build site) is implemented and tested.

Two findings are open.

M1 (bug): the third part of RR-emit-02 still fails. A second RunAsync on the same UseTelemetry() app resolves services against the logger factory that the first run already disposed. I confirmed this with one targeted probe: the first run returned 0, and the second returned 1 with "Cannot access a disposed object. Object name: 'LoggerFactory'."

M2 (suggestion): NuruApp now implements IAsyncDisposable and the caller owns disposal, but the user docs and changelog do not say so, and the current lifetime text is wrong for singletons.

Checks: I ran no build, test suite or audit. The only command was that probe, a temporary runfile outside the repository, since deleted. It needed a second attempt because the first had compile errors in the probe itself. The same probe also checked a behavior that takes IConfiguration in an app without AddConfiguration; it received a non-null configuration, so I raised nothing there.

I recorded the misread of RR-emit-02 under Learnings in work.md and the round status under Results. The recorded test runs cover four generator and routing files and no telemetry test, so the M1 fix needs a regression test.

## Reviewer detail

fix pass needed for open findings M1, M2
