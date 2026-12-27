# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e819cd0375e8108cd65ec5901a271c8ab0e77ded..4fec0656dfe4928d565712fdd9a9845f0122b98d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/nuru-app.cs:108

Violation, now fixed. The telemetry logger factory held in the per-app state went stale after the first run, so a second RunAsync on the same UseTelemetry() app exited 1 with a disposed LoggerFactory. Fix applied in a55605872: generated code now takes app.TelemetryLoggerFactory, a per-app forwarding factory whose loggers look up app.LoggerFactory on every BeginScope, IsEnabled and Log call and fall back to NullLogger when there is none. The early return in EnsureServicesInitializedLocked is now harmless, because the stored factory never changes for an app. Recurrence is covered by Should_export_cached_and_new_service_logs_on_the_second_run in telemetry-04-otlp-endpoint-paths.cs, which checks a cached service and a newly resolved service in run two.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/configuration.md:164

Opportunity, documentation drift, now fixed. The page said singletons live for the process and are disposed at the end of that lifetime. Fix applied in a55605872: the table says one instance per app, the text says the caller disposes NuruApp after its last call and lists what that releases, an `await using` example is included, and the changelog Unreleased section has an entry for IAsyncDisposable and per-app state.

## Reviewer notes

Reviewed the fix delta e819cd037..4fec0656d against the goal restatement, the card and the round 1 findings. I read the forwarding logger factory in nuru-app.cs, the flush path that clears and disposes the run's factory, the generated setup and service initialization, the behavior initializers, runtime DI, the REPL emitter, the updated generator tests, the new telemetry test, the configuration page and the changelog.

M1 is fixed: every place that used app.LoggerFactory as an injection source now uses the forwarding factory. The REPL emitter still passes app.LoggerFactory, which is correct because a REPL session lives inside one run. With telemetry off at runtime, loggers resolve to NullLogger as before. AddLogging still takes precedence and its factory is still owned and disposed by the app state.

M2 is fixed: the documentation matches the code.

The restatement now includes refreshing the logger factory on every run, so the misread recorded in round 1 is corrected. The recorded results cover the fix with a build, three test files and an audit.

One targeted command checked a suspected flake in the new test: telemetry-04 run directly with DOTNET_PROCESSOR_COUNT set to 2 and 1, twice each. The new test passed all four times. An older test in that file failed both times at 1 processor; I did not compare it with the base commit and raised no finding. No new findings.
