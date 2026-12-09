# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/622-fix-twa0053-in-tests-samples-and-benchmarks-and` vs `master`

## Summary

The change turns TWA0053 back on and strips comments that sat outside Purpose, Design, and Open Questions from 345 files under `tests/` and `runfiles/`. Rules and constraints from those comments are rewritten into those regions. `dotnet_diagnostic.TWA0053.severity = none` is gone from `.editorconfig`, and the `TWA0053` entry is gone from `.timewarp/suppression-baseline.json`. No `#pragma`, `<NoWarn>`, or `SuppressMessage` for TWA0053 was added.

A Roslyn parse of the 345 changed C# files (`dotnet run /tmp/review-622.cs`) compared each file's token sequence and its non-region directives with `master`. Both sequences match on every file, so live statements, assertions, and preprocessor directives are unchanged. The same parse found no TWA0054 match (parenthesized task id or date, or `since` / `until` / `before` / `from` / `as of` plus an id or date) in comment trivia. The 94 comment trivia hits that appear only when the walk descends into directive trivia are the `//` tails of `#pragma warning` lines. The analyzer's own walk does not treat those tails as comments. Sampled files (`call-probes.cs`, `operation-endpoint-derivation.cs`, `help-01-per-route-help.cs`, `generator-57`, `generator-64`, `daemon-01-server.cs`) match that shape. `operation-endpoint-derivation.cs` is 499 lines.

The recorded `## Results` and `### How to validate` cover the build, the CI multi-mode assembly compile, a beta.22 analyzer scan (0 TWA0053 and 0 TWA0054 in 983 files), and the per-file test run with the 52 failures checked against the base commit. This review did not re-run `./bin/dev build`, `./bin/dev test`, or `ganda repo audit`. Token identity agrees with the claim that those 52 failures are unchanged by this diff.

The implementer restatement narrows the named folders. That mismatch is recorded under `## Learnings` on `task.md`. It is not an open finding: `samples/Directory.Build.props` and `benchmarks/Directory.Build.props` do not import the root props and do not reference TimeWarp.SourceGenerators, so those trees emit no TWA0053 at the rule's default severity. The requirements bar is zero diagnostics and the opt-out removed.

## Issues

<!-- No issues. -->
