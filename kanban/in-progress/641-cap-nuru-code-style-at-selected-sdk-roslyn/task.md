# Cap Nuru CodeStyle at selected SDK Roslyn

## Description

Extend Nuru's existing exact SDK/Roslyn package ceiling to cover the private
`Microsoft.CodeAnalysis.CSharp.CodeStyle` package while preserving the existing
`Microsoft.CodeAnalysis.CSharp=sdk-roslyn` rule. On SDK 11.0.101 the compiler is Roslyn 5.12.0;
NuGet offers CodeStyle 5.13.0, whose Roslyn assemblies can fail with CS9057 on this SDK. Keep
CodeStyle 5.12.0 eligible and defer 5.13.0 until the SDK compiler is compatible.

Add the exact CodeStyle ID under `[ganda.audit]`, retaining the CSharp rule and all other audit
settings. Add a one-line reason comment that names task 641, as required for audit exceptions.

Check `Microsoft.CodeAnalysis.Analyzers` 5.13.0 independently. The package is repo-local and the
existing package comment says it may move; do not cap it unless a controlled build under the
selected SDK proves that 5.13.0 needs Roslyn 5.13 (for example, reproduces CS9057 with CodeStyle
left at 5.12.0). If it is compatible, leave it uncapped and record that result. Do not cap
`Microsoft.CodeAnalysis.NetAnalyzers`, `Microsoft.CodeAnalysis.BannedApiAnalyzers`, or unrelated
analyzers.

Use the same exact-ID style as the existing ceiling, for example:

```ini
package-pin-currency.ceiling = Microsoft.CodeAnalysis.CSharp=sdk-roslyn, Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn
```

Preserve any required `ganda repo audit --fix` changes and necessary CI fixes. Do not launch a
wave, release, change package versions except as the audit requires, or alter the existing
`Microsoft.CodeAnalysis.CSharp` pin.

## Checklist

- [x] Confirm the selected SDK/Roslyn and existing package references; document why CodeStyle needs the ceiling.
- [x] Test Microsoft.CodeAnalysis.Analyzers 5.13.0 independently with CodeStyle at 5.12.0; cap Analyzers only if the compatibility failure is reproduced.
- [x] Add the exact CodeStyle ceiling beside the existing CSharp ceiling, preserving other settings and adding the task 641 reason comment.
- [x] Verify audit, outdated/deferred version selection, and one-repo wave dry-run against the changed config; use an isolated checkout if Ganda resolves a linked worktree to origin-home.
- [x] Build and run relevant tests under SDK 11.0.101, record the Analyzer trial, and preserve audit --fix changes.
- [x] Commit and publish only this task's result; do not launch a wave or release packages.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-23)

## Notes

The current root `.editorconfig` already caps `Microsoft.CodeAnalysis.CSharp` at SDK Roslyn.
`Directory.Packages.props` pins CSharp and CodeStyle at 5.12.0, and Microsoft.CodeAnalysis.Analyzers
at 5.12.0. The Nuru analyzer project references `Microsoft.CodeAnalysis.Analyzers` as an
analyzer-authoring package. The latest listed CodeStyle and Analyzers versions are both 5.13.0;
only CodeStyle is already proven incompatible with the selected Roslyn host.
