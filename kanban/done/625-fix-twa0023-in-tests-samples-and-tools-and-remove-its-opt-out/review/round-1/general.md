# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/625-fix-twa0023-in-tests-samples-and-tools-and-remove` vs `master`

## Summary

The change turns TWA0023 back on. Identifiers under `tests/`, `runfiles/`, and `tools/dev-cli/` are renamed so they end with the type stem (`app` to `nuruApp`, `terminal` to `testTerminal`, `_formatter` to `Rdi15Formatter`, and the same pattern through the dev CLI). `dotnet_diagnostic.TWA0023.severity = none` and the task 610 comment are gone from `.editorconfig`. The `TWA0023` count is gone from `.timewarp/suppression-baseline.json`. The `TimeWarp.SourceGenerators` pin comment now says the repo builds clean with TWA0023, TWA0053, and TWA0054 on. No `#pragma`, `<NoWarn>`, or `SuppressMessage` for those rules was added.

Thirty-nine new `[TypeStemIdentifier]` uses sit on names an outside contract fixes: CLI option or route parameter names the tests pass, JSON member names the tests send (`--Body`, `{"Body":...}`, schema keys such as `Mode` and `Options`), and `HbcWebApplicationBuilder.Services`, which mirrors `WebApplicationBuilder.Services`. Properties that already carry `[Option("name")]` were renamed instead (`NeTarget`, `NeTier`, `OutputFileInfo`, `BindIPAddress`). A diff pass over quoted strings shows route patterns, JSON payloads, and assertion text unchanged except where an interpolated variable was renamed with its symbol. The 39 attributes match the list under `## Results`.

The renames exposed a generator bug, and the diff fixes it. `BindServicesParameter` inserts a local of the delegate's parameter name bound to the emitted `services` parameter when that name is not already `services`. generator-16 covers a lambda named `serviceCollection` and the existing method-group case. The recorded test run includes that file.

The recorded `## Results` and `### How to validate` cover `./bin/dev build`, the CI assembly built with analyzers on (0 TWA0023, was 4,433), the standalone parse (0, was 8), the 66 runfiles outside that assembly (0 TWA0023, was 651), `tests/devcli-consumer-check`, `dev self-install`, and `./bin/dev test` on the 319 edited Jaribu files. The 33 failures are recorded against the base commit, including the `zsh` gap and the repl-03b IDE1006 that was fixed and rerun. This review did not re-run `./bin/dev build`, `./bin/dev test`, or `ganda repo audit`.

The implementer restatement narrows the named folders. That mismatch is recorded under `## Learnings` on `task.md`. It is not an open finding. `samples/`, `benchmarks/`, `spikes/`, and `tools/nuru-key-bindings` do not import the root `Directory.Build.props` and do not reference `TimeWarp.SourceGenerators`, which is the package that reports TWA0023. They emit no TWA0023 at the rule's default severity. The requirements bar is zero diagnostics and the opt-out removed.

## Issues

<!-- No issues. -->
