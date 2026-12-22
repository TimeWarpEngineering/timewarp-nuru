# Cap analyzer Roslyn at selected SDK

## Description

Add a root `.editorconfig` package-pin ceiling for
`Microsoft.CodeAnalysis.CSharp=sdk-roslyn`. The Nuru analyzer is compiled against the
consumer-provided Roslyn compiler, and the selected SDK is 11.0.101 (Roslyn 5.12). Fresh
`ganda nuget outdated --package 'Microsoft.CodeAnalysis.*'` reports CSharp 5.12.0 → 5.13.0;
allowing that update would raise the minimum compiler required to load the analyzer.

Use the exact CSharp package ID, not a wildcard. `Directory.Packages.props` also contains
`Microsoft.CodeAnalysis.NetAnalyzers` 11.0.101 and `BannedApiAnalyzers` 5.6.0, and Nuru's
existing comment says its repo-local `CodeStyle` and `Analyzers` packages may move. Keep
those package versions outside this ceiling. Preserve all other `.editorconfig` settings.

Verify the installed Ganda ceiling-aware audit and outdated selection: CSharp 5.12.0 is
eligible, 5.13.0 is deferred, and no unrelated package is capped. Run a targeted wave dry-run
using supported Ganda options and record the selected/deferred versions. Run the normal
build, CI tests, standalone tests, and audit. Commit everything
`ganda repo audit --fix` changes, including package pins and the source release version bump;
those fixes are the required baseline. Do not cut a release or launch a wave.

One other dependency change is allowed, to clear the red `samples` CI check (NU1903,
GHSA-r5w3-c3gf-w53h): pin `YamlDotNet` to a compatible patched version, 18.1.2 or newer, for
the `samples/aspire-otel/apphost.cs` runfile only (CI names it `apphost.cs.csproj`). If central
package management needs the version in `Directory.Packages.props`, only that sample may
reference it. Do not suppress the warning or change any other dependency, including Aspire.

## Checklist

- [x] Confirm the CSharp analyzer-host coupling and record the exact package IDs in scope.
- [x] Add `Microsoft.CodeAnalysis.CSharp=sdk-roslyn` to the root `[ganda.audit]` section.
- [x] Verify audit/outdated selection and a no-launch wave dry-run; confirm 5.13 is deferred.
- [x] Run build, CI tests, standalone tests, and audit; record results.
- [x] Commit the `ganda repo audit --fix` baseline (package pins and the source version bump), then rerun build, CI tests, standalone tests, and audit on that tree.
- [ ] Pin `YamlDotNet` 18.1.2 or newer for `samples/aspire-otel/apphost.cs` only, with no warning suppression.
- [ ] Verify the sample restores and builds without NU1903 (`./bin/dev workflow --mode pr --stage samples`), then rerun build, CI tests, standalone tests, and audit.
- [x] Cut no release and launch no wave.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-22)

## Notes

The analyzer component compiles against `Microsoft.CodeAnalysis.CSharp` but the package
suppresses its Roslyn dependency when packed; the consumer compiler supplies Roslyn. The
repo's `global.json` selects the .NET 11 SDK band, and local SDK 11.0.101 uses Roslyn 5.12.
Other Microsoft.CodeAnalysis package IDs use different version schemes or have repo-local
policy comments allowing them to move; do not include them in this ceiling.

## Resume note

2026-12-22

```text
Spec correction: keep and commit every change made by ganda repo audit --fix, including dependency pins and the package version bump; audit --fix changes are the intended baseline. The earlier instruction to leave package pins/version unchanged is superseded. Re-run build/tests and audit after these fixes, verify the exact CSharp ceiling still defers 5.13. No release or wave launch.
```
