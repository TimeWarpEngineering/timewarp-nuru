# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5b2c2dbcd0d6295859e3f21a452a27fc8aaa1653..e819cd0375e8108cd65ec5901a271c8ab0e77ded
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:266

Violation. The telemetry logger factory held in the per-app state goes stale after the first run, so the third part of RR-emit-02 is not fixed. EnsureServicesInitializedLocked returns early when __fw_NuruApp == app, before it assigns __nuruLoggerFactory. With UseTelemetry(), each RunAsync creates a new app.LoggerFactory, and FlushTelemetryAsync disposes it and sets it to null when the run ends. Trigger: one app with UseTelemetry() and an OTLP endpoint calls RunAsync twice, and the second run first resolves a service that takes ILoggerFactory. Impact: the second run exits 1. Services, __fw_ILogger_* fields and behaviors built in the first run also keep loggers from the disposed factory. The nuru-app.cs Design region says cached services live across repeated calls, which does not hold here. Confirmed with one targeted command, `dotnet run probe.cs` on a temporary runfile outside the repository, run to check this one suspected bug: first=0, second=1, stderr "Cannot access a disposed object. Object name: 'LoggerFactory'." The failure predates this change. Task 643 labelled the trigger constructed, and I found no org app that does this. It stays a bug because this card orders RR-emit-02 fixed, names refreshing the logger factory on every run in its fix text, and ticks the item as done. Fix: make the state follow the current telemetry factory on every call. When the incoming factory differs from the stored one, update __nuruLoggerFactory and make the logger fields and already built services and behaviors log through the live factory, for example through a per-app forwarding ILoggerFactory. Alternatively, keep one telemetry factory for the app's lifetime and dispose it in DisposeAsync, provided the run still exports buffered logs before a CLI exits. Recurrence: a test that runs one telemetry app twice, with one logger-taking service first resolved in run one and another first resolved in run two, and checks that both log in run two.

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/features/configuration.md:164

Opportunity, documentation drift. The new ownership rule is written only in Design regions. NuruApp is now a public IAsyncDisposable, and singletons, single-run scoped services, behaviors and AddLogging factories are released only when the caller disposes the app. The user page says AddSingleton gives "One instance for the process" in the REPL, and line 168 says IDisposable and IAsyncDisposable instances "are disposed at the end of that lifetime". Singletons are now one per app, and nothing disposes them unless the caller does. Trigger: a user follows this page, registers a disposable singleton, and ends with `return await app.RunAsync(args);`. Impact: the singleton is never disposed, although the page says it is. The changelog Unreleased section also has no entry for the new IAsyncDisposable contract or for per-app instances. Fix: change the table to one instance per app, state that the caller disposes NuruApp after its last call (`await using NuruApp app = ...`) and what that releases, and add a changelog entry under Unreleased. Recurrence: none proposed; this is prose that follows a public API change.

## Reviewer notes

I reviewed the full source and test diff, the emitter files around it, the generated output for generator-15b and generator-70, the runtime NuruApp and command leases, and the RR-emit-02 evidence from task 643.

State ownership is sound. Each call creates a __NuruCall that points at its own app's __AppState, and an AsyncLocal selects it, so nested and concurrent calls do not mix apps. I found no emitted read of that state outside a call. First use is serialized by a per-app lock.

Disposal is sound. The runtime DI root, singletons, behaviors and AddLogging factories are tracked once and released in reverse order. DisposeAsync is safe to call twice, and a call after disposal throws ObjectDisposedException. The source-gen mediator bridge is deliberately left undisposed, and the services Design region gives the reason. That region also states the ownership rule RR-emit-13 asked for.

The new tests build two apps at one site, interleave their runs, and check terminal output, instance reuse, disposal and logger factory identity. No existing assertion was weakened; the edits to older tests are renames and disposal.

One part of RR-emit-02 remains: the telemetry logger factory is stale on a second RunAsync of the same app (M1). The public disposal contract is missing from the user docs and changelog (M2). The HttpClient fields are still static, but the card does not name them, so I raised no finding.

The goal restatement dropped the telemetry part of RR-emit-02, and I recorded that as a misread in work.md.
