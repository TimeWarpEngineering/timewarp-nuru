# Delete three parts of the dev CLI

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-ci-tool-03:** dev build --clean does not clean what it builds.
- [ ] **RR-ci-tool-05:** dev analyze depends on a tool that nothing installs.
- [ ] **RR-ci-tool-13:** The telemetry proof is 772 lines that nothing runs.

## What to do

- `dev build --clean` cleans Debug while the build makes Release, and `dev clean` already does the job.
- `dev analyze` needs a tool that nothing installs. Delete the tool manifest with it.
- Nothing runs the telemetry proof. If its rules matter, test them with an `ActivityListener` in the normal suite.

## Findings

### RR-ci-tool-03

- **Where:** `dc/endpoints/build-command.cs:65-79`; `:100-105`
- **Fix:** delete the option. `dev clean` removes every `bin` and `obj` folder, and the pipeline already uses it. The other fix is
  `.WithConfiguration("Release")`.

### RR-ci-tool-05

- **Where:** `dc/endpoints/analyze-command.cs:72-97`; `.config/dotnet-tools.json`
- **Fix:** delete the command. The Roslynator analyzers already run in each build with warnings as errors, and `dev format --fix` applies fixes. A
  text search found no use of the other three tools in the manifest either, so delete the manifest too.

### RR-ci-tool-13

- **Where:** `dc/telemetry-proof/proof.cs`; `dc/telemetry-proof/otlp-traces.cs`
- **Fix:** delete the folder. If the span rules matter, test `WorkflowStageSpan` and `IncomingTraceContext` with an `ActivityListener` in the normal
  test suite, which needs no network and no protobuf.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T60 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
