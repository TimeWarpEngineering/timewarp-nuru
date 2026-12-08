# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch `task/618-use-generated-regex-in-nupkg-layout-check-to-avoid` vs `master`, product commit `91d015a6` (`source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs`, +6 / -7)

## Summary

The change makes `NupkgLayoutCheck` an `internal static partial class` and replaces the runtime
`new Regex(..., Compiled)` field with a `[GeneratedRegex]` `private static partial Regex TfmSegmentRegex()`
method. The one call site, `PackagePathNamesFile`, now calls `TfmSegmentRegex()`. Risk is low: the
pattern (`^net\d+(\.\d+)*$`) and the matching options (`IgnoreCase | CultureInvariant`) are the same,
and only `RegexOptions.Compiled` is dropped, which the task itself asks for. No issues found.

## What was checked

- **Against the task and the restatement.** Each requirement is met: `partial` class, the
  `[GeneratedRegex]` attribute with the exact pattern and options the task names, a `private static
  partial` method, the updated call site, and fully-qualified `System.Text.RegularExpressions` names
  with no new `using`. The implementer restatement matches the task; there is no misread.
- **Call sites.** `rg TfmSegmentRegex` finds only the declaration and the one call in the same file.
  `NupkgLayoutCheck` has no second declaration, so `partial` does not merge with anything.
- **Other runtime regexes in the shipped content.** `rg Regex source/timewarp-nuru-devcli/content`
  finds no other use, so no second `SYSLIB1045` site ships to consumers. The `new Regex` fields in
  `tools/dev-cli/services/green-key-*.cs` are repo-only and are not packed as content.
- **Where the file compiles.** It is a `Compile Include` in `tests/timewarp-nuru-tests/devcli/Directory.Build.props`
  and in `tests/ci-tests/Directory.Build.props`, and the repo dev CLI compiles it under AOT. All are
  net11.0 SDK builds, where the regex source generator runs by default.
- **Shipping.** `source/Directory.Build.props` is at `4.0.0-beta.22` and the newest tag is
  `v4.0.0-beta.21`, so the fix ships in the next release without a version bump on this task.
- **Check weakening.** No test, assertion, `.editorconfig` severity, or suppression changed. The
  diagnostic is fixed at the source, not silenced.
- **Recorded gates.** `## Results` records `./bin/dev build` at 0 warnings, the three
  `nupkg-layout-0*` test files (4/4, 3/3, 3/3; file 02 exercises `ResolvePublishedEntry`, which
  reaches the regex with a `net11.0` segment), and `dev self-install` under AOT. That covers the
  change. The CI multi-mode assembly also includes this file and was not run locally; CI runs it.
  No gate was re-run for this review and no targeted command was needed.

## Issues

None.

## Follow-up (not a finding)

This repo does not raise `SYSLIB1045` for `source/timewarp-nuru-devcli/content/`, so a later runtime
`Regex` in a shipped content file would again pass here and fail in a consumer. The task does not ask
for a guard, and the companion `timewarp-architecture` task 583 isolates the consumer that failed.
A severity entry for that path is a possible later task.
