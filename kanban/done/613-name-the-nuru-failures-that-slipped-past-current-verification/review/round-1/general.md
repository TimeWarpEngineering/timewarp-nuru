# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** `skills/tw-nuru-verify/` on `task/613-name-the-nuru-failures-that-slipped-past-current` vs merge-base `751ad3d8`, judged against the task and `## Goal (implementer restatement)`, with the recorded `## Results` and `### How to validate`.

## Summary

The change amends the existing consumer check in two places that the named failures actually missed. The telemetry probe no longer adds `TelemetryBehavior` itself, and `cases.tsv` expects `command.name` plus `POST /v1/traces` when `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf` is set. The docs classifier treats a snippet whose errors are all in `*.g.cs` as `broken`. That matches nuru#552, nuru#551, nuru#585, and nuru#586, and it matches `UseTelemetry` registering `TelemetryBehavior` and `NuruOtlpEndpoint.Configure` appending `/v1/{signal}` for http/protobuf. Failures the skill would not catch stay as repo tests, with a stated rule. The restatement matches the task. The recorded consumer-check runs cover the skill change. No issues.

## Issues
