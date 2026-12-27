# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e819cd0375e8108cd65ec5901a271c8ab0e77ded..4fec0656dfe4928d565712fdd9a9845f0122b98d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/nuru-app.cs:108

Violation, now fixed. The telemetry logger factory held in the per-app state went stale after the first run, so a second RunAsync on the same UseTelemetry() app exited 1 with a disposed LoggerFactory. Fix applied in a55605872: generated code now takes app.TelemetryLoggerFactory, a per-app forwarding factory whose loggers look up app.LoggerFactory on every BeginScope, IsEnabled and Log call and fall back to NullLogger when there is none. The early return in EnsureServicesInitializedLocked is now harmless, because the stored factory never changes for an app. Recurrence is covered by Should_export_cached_and_new_service_logs_on_the_second_run in telemetry-04-otlp-endpoint-paths.cs, which checks a cached service and a newly resolved service in run two.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/configuration.md:164

Opportunity, documentation drift, now fixed. The page said singletons live for the process and are disposed at the end of that lifetime. Fix applied in a55605872: the table says one instance per app, the text says the caller disposes NuruApp after its last call and lists what that releases, an `await using` example is included, and the changelog Unreleased section has an entry for IAsyncDisposable and per-app state.

## Reviewer summary

Round 2 reviewed the fix delta (e819cd037..4fec0656d, product commit a55605872). M1 and M2 are both fixed, there are no new findings, and the disposition is clean.

M1: loggers taken from the telemetry factory now look up app.LoggerFactory each time they are used. Services and behaviors cached in the first run therefore log through the current run's factory. After the flush they fall back to a null logger and no longer reach a disposed factory. The new regression test runs one app twice against two collectors. It checks that a service cached in run one and a service first resolved in run two both export in run two.

M2: the configuration page and the changelog now describe per-app singletons and disposal by the caller.

Checks: I ran no full build, test suite or audit. I ran one targeted command, `dotnet run tests/timewarp-nuru-tests/telemetry/telemetry-04-otlp-endpoint-paths.cs`, with DOTNET_PROCESSOR_COUNT set to 2 and to 1, twice each. The suspicion was that the new test is flaky, because it reads the collector body right after RunAsync while the flush waits at most 2 seconds. The new test passed all four times. With 2 processors the whole file passed both times. With 1 processor an older test, Should_export_http_signals_to_v1_paths_for_base_env_endpoint, failed both times. The fix commit did not change that test's body. It is the first test in the file to export, and at 2 processors it took 1.57 s and 2.05 s against the 2 s flush limit. I did not run it on the base commit, and I raised no finding because I know of no org runner with one processor.

Risk: the new test always runs after that first export has warmed things up. If it were run alone on a very slow machine, it could hit the same 2 second limit.

I updated the review disposition under Results and the misread note under Learnings in work.md, and left the files unstaged for the host.
