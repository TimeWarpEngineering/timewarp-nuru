# Join the caller's trace from TRACEPARENT

## Description

A command-line app that runs inside a traced process should join that trace through the `TRACEPARENT` environment variable. Nuru does not read it. By a review's count, nine copies of a file in our repositories do it instead, by writing to a private .NET field.

## Checklist

- [x] Read `TRACEPARENT` in Nuru's telemetry and pass the parsed parent to `StartActivity`. Write to no private field
- [x] Ignore a missing or malformed value
- [x] Tests: a valid parent, none, and a malformed one
- [x] Describe it in the telemetry documentation
- [x] List the repositories that have a copy (`incoming-trace-context.cs`) in `work.md`. Deleting those copies is not part of this task

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-25), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-25. It comes from recommendation T28, finding RR-tooling-05, of the repository review in timewarp-mediator task 058. The copy to compare with is `tools/dev-cli/endpoints/incoming-trace-context.cs` in timewarp-mediator. The telemetry code is `source/timewarp-nuru/telemetry/telemetry-behavior.cs`. The timewarp-mediator task that deletes its copy waits for this one and for a release.
