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

## Goal (implementer restatement)

`NupkgLayoutCheck` ships to consumer dev CLIs as a compiled content file. Its runtime-constructed
`Regex` trips `SYSLIB1045` under a consumer `.editorconfig` with warnings as errors, and
`RegexOptions.Compiled` does nothing under NativeAOT. Replace it with a source-generated regex.

Acceptance criteria:

- `NupkgLayoutCheck` is `internal static partial class`.
- `TfmSegmentRegex` is a `[GeneratedRegex(@"^net\d+(\.\d+)*$", IgnoreCase | CultureInvariant)]`
  `private static partial Regex TfmSegmentRegex()` method, with fully-qualified
  `System.Text.RegularExpressions` names (no new usings), and the call site calls `TfmSegmentRegex()`.
- Same pattern semantics as before (no `Compiled` flag; it is meaningless for generated regex).
- `./bin/dev build` passes with zero warnings and the `nupkg-layout-0*` devcli tests pass.

## Checklist

- [x] Convert `NupkgLayoutCheck.TfmSegmentRegex` to `[GeneratedRegex]` (`partial class`)
- [x] Run `./bin/dev build` and targeted `nupkg-layout` tests

## Session

- Created: 2226958 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2bdcde41-1ab8-4916-8195-3ff104dab84c, max-turns 500, Done — 2026-12-08T13:12:52Z
- Review oracle: round 1, effort 1, roster general, reviewer claude (vendor anthropic, model claude-fable-5-2), session 760b8331-c085-47fa-9df4-d265d8823875, max-turns 80, Done — 2026-12-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session 760b8331-c085-47fa-9df4-d265d8823875, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-08T13:14:13Z

## Review

- Round 1: Done

## Notes

- Triggered by `timewarp-architecture` PR #772 (`template-smoke` failure on `TimeWarp.Nuru.DevCli` `4.0.0-beta.21`). Companion fix in `timewarp-architecture` task 583 isolates `artifacts/template-smoke/` from the monorepo `.editorconfig`.

## Results

`NupkgLayoutCheck` (shipped to consumer dev CLIs as the `content/any/services/nupkg-layout-check.cs`
content file) now uses a source-generated regex. The class is `internal static partial`, and the
runtime `new Regex(..., Compiled)` field is replaced by
`[GeneratedRegex(@"^net\d+(\.\d+)*$", IgnoreCase | CultureInvariant)] private static partial Regex TfmSegmentRegex()`,
with fully-qualified `System.Text.RegularExpressions` names so it compiles under any consumer
`global-usings.cs`. The pattern and matching options are unchanged. `RegexOptions.Compiled` is
dropped because it has no effect on a generated regex. This fixes `SYSLIB1045` for consumers that
compile the content file with warnings as errors (the `timewarp-architecture` `template-smoke`
failure on `TimeWarp.Nuru.DevCli` `4.0.0-beta.21`), and the regex is now built at compile time under NativeAOT.

Gates:

- `./bin/dev build`: passed, 0 warnings, 0 errors.
- `./bin/dev test` takes no file arguments in this repo, so each file ran alone, one after another, with `dotnet run --file`:
  - `tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs`: 4/4 passed.
  - `tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs`: 3/3 passed (covers `ResolvePublishedEntry`, which calls `TfmSegmentRegex()`).
  - `tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs`: 3/3 passed.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` (the repo dev CLI compiles `content/any/services/*.cs` under AOT): succeeded, with no diagnostic from this file. It printed one TW0007 warning in `tools/dev-cli/endpoints/analyze-command.cs`. That warning was already there and this change did not touch the file.
- No package reference changed, so `deps check` does not apply.

### Review disposition

- Rounds: 1. Effort 1, roster `general`.
- Final counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 / 0 / 0.
- Disposition: `clean`. No findings were raised, so there is no wontfix and no escalation.
- The review read the diff, the call sites, and this record. It did not re-run the gates.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

```bash
./bin/dev build
dotnet run --file tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs
grep -n "GeneratedRegex\|partial" source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs
```

Expect: the build reports 0 warnings, all three tests in the gate-parity file pass
(`Resolve Published Entry_directory_package_path_appends_file_name` covers a `net11.0` TFM segment
treated as a directory), and the grep shows `internal static partial class NupkgLayoutCheck` and the
`[System.Text.RegularExpressions.GeneratedRegex(...)]` partial method. No
`new System.Text.RegularExpressions.Regex` is left in the file.
