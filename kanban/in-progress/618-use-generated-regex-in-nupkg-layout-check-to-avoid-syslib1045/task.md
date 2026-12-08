# Use GeneratedRegex in NupkgLayoutCheck to avoid SYSLIB1045

## Description

`source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs` (lines 37–39) defines `TfmSegmentRegex` using a runtime `new System.Text.RegularExpressions.Regex(...)` call with `RegexOptions.Compiled`.

Because `TimeWarp.Nuru.DevCli` ships `content/any/**/*.cs` as compiled `contentFiles` into consumer dev CLIs (which often use `PublishAot=true`, `TreatWarningsAsErrors=true`, and `SYSLIB1045` as warning), compiling `nupkg-layout-check.cs` under a consumer `.editorconfig` fails with:

```text
content/any/services/nupkg-layout-check.cs(37,82): error SYSLIB1045: Use 'GeneratedRegexAttribute' to generate the regular expression implementation at compile-time.
```

This broke `timewarp-architecture` `template-smoke` CI on `TimeWarp.Nuru.DevCli` `4.0.0-beta.21` (PR #772 / run `47991420870`). Using `[GeneratedRegex]` also aligns better with AOT compilation (`RegexOptions.Compiled` falls back to interpreter under NativeAOT).

## Requirements

- In `source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs`:
  - Mark `internal static partial class NupkgLayoutCheck` as `partial`.
  - Replace the static `TfmSegmentRegex` field with a `[System.Text.RegularExpressions.GeneratedRegex(@"^net\d+(\.\d+)*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]` `private static partial System.Text.RegularExpressions.Regex TfmSegmentRegex();` method and update the call site at line 231 (`!TfmSegmentRegex().IsMatch(lastSegment)`).
- Keep fully-qualified type names (or existing using conventions of `content/any/`) so consumer dev CLIs with different `global-usings.cs` compile cleanly.
- Verify existing `nupkg-layout` tests and dev-cli build/tests pass with zero warnings.

## Checklist

- [ ] Convert `NupkgLayoutCheck.TfmSegmentRegex` to `[GeneratedRegex]` (`partial class`)
- [ ] Run `./bin/dev build` and targeted `nupkg-layout` tests

## Session

- Created: 2226958 (2026-12-08)

## Notes

- Triggered by `timewarp-architecture` PR #772 (`template-smoke` failure on `TimeWarp.Nuru.DevCli` `4.0.0-beta.21`). Companion fix in `timewarp-architecture` task 583 isolates `artifacts/template-smoke/` from the monorepo `.editorconfig`.
